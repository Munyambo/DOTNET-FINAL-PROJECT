using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using RMSWebApi.Data;
using RMSWebApi.Models;

namespace RMSWebApi.Tests;

// xUnit makes a new instance of this class for every test, so every test gets its own
// empty database and the totals below can be exact.
public class ReportsTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    public void Dispose() => _factory.Dispose();

    private HttpClient _admin = null!;
    private HttpClient _customer = null!;
    private Branch _branchA = null!, _branchB = null!, _branchEmpty = null!;
    private MenuItem _pizza = null!, _juice = null!;

    // Creates: 3 branches (A, B, Empty), Pizza (10.00) and Juice (2.50), and these orders:
    //   A: pizza x2 + juice x2 = 25.00 Completed
    //   A: pizza x1            = 10.00 Completed
    //   B: juice x4            = 10.00 Completed
    //   B: pizza x1            = 10.00 Cancelled
    //   A: juice x1            =  2.50 Pending
    private async Task SeedAsync()
    {
        _admin = await _factory.AdminClientAsync();
        _customer = await _factory.CustomerClientAsync("reports-customer@test.com");

        _branchA = await CreateBranchAsync("A Branch");
        _branchB = await CreateBranchAsync("B Branch");
        _branchEmpty = await CreateBranchAsync("C Empty Branch");

        var category = (await (await _admin.PostAsJsonAsync("/api/Category/Create", new Category { Name = "Food" })).Content.ReadFromJsonAsync<Category>())!;
        _pizza = await CreateItemAsync("Pizza", 10.00m, category.Id);
        _juice = await CreateItemAsync("Juice", 2.50m, category.Id);
        // stock so the orders below can be placed
        _factory.SetStock(_branchA.Id, _pizza.Id, 100);
        _factory.SetStock(_branchA.Id, _juice.Id, 100);
        _factory.SetStock(_branchB.Id, _pizza.Id, 100);
        _factory.SetStock(_branchB.Id, _juice.Id, 100);

        await OrderAsync(_branchA, OrderStatus.Completed, (_pizza, 2), (_juice, 2));
        await OrderAsync(_branchA, OrderStatus.Completed, (_pizza, 1));
        await OrderAsync(_branchB, OrderStatus.Completed, (_juice, 4));
        await OrderAsync(_branchB, OrderStatus.Cancelled, (_pizza, 1));
        await OrderAsync(_branchA, OrderStatus.Pending, (_juice, 1));
    }

    private async Task<Branch> CreateBranchAsync(string name) =>
        (await (await _admin.PostAsJsonAsync("/api/Branch/Create", new Branch { Name = name })).Content.ReadFromJsonAsync<Branch>())!;

    private async Task<MenuItem> CreateItemAsync(string name, decimal price, Guid categoryId) =>
        (await (await _admin.PostAsJsonAsync("/api/MenuItem/Create", new MenuItem { Name = name, Price = price, CategoryId = categoryId })).Content.ReadFromJsonAsync<MenuItem>())!;

    // places an order as the customer, then sets the wanted status as the admin
    private async Task<Guid> OrderAsync(Branch branch, string status, params (MenuItem Item, int Quantity)[] lines)
    {
        // reports are not about stock: make sure the branch has enough of every dish
        foreach (var l in lines) _factory.SetStock(branch.Id, l.Item.Id, 1000);

        var res = await _customer.PostAsJsonAsync("/api/Order/Checkout", new
        {
            branchId = branch.Id,
            items = lines.Select(l => new { menuItemId = l.Item.Id, quantity = l.Quantity }).ToArray()
        });
        res.EnsureSuccessStatusCode();
        var id = (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        if (status != OrderStatus.Pending)
            (await _admin.PutAsJsonAsync($"/api/Order/UpdateStatus/{id}", new UpdateStatusRequest { Status = status })).EnsureSuccessStatusCode();
        return id;
    }

    private void SetOrderDate(Guid orderId, DateTime utc)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiContext>();
        db.Orders.Find(orderId)!.OrderDate = utc;
        db.SaveChanges();
    }

    private async Task<JsonElement> GetJsonAsync(string url) =>
        await _admin.GetFromJsonAsync<JsonElement>(url);

    private static string Today => DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
    private static string DaysFromToday(int days) => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(days).ToString("yyyy-MM-dd");

    // ---------- access ----------

    public static IEnumerable<object[]> AllReports() =>
    [
        ["/api/Reports/Dashboard"],
        ["/api/Reports/SalesPerBranch"],
        ["/api/Reports/TopItems"],
        ["/api/Reports/OrdersByStatus"],
    ];

    [Theory]
    [MemberData(nameof(AllReports))]
    public async Task Report_Anonymous_ReturnsUnauthorized(string url)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync(url)).StatusCode);
    }

    [Theory]
    [MemberData(nameof(AllReports))]
    public async Task Report_AsCustomer_ReturnsForbidden(string url)
    {
        var customer = await _factory.CustomerClientAsync("reports-forbidden@test.com");
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync(url)).StatusCode);
    }

    [Theory]
    [MemberData(nameof(AllReports))]
    public async Task Report_AsStaff_ReturnsForbidden(string url)
    {
        var admin = await _factory.AdminClientAsync();
        var branch = (await (await admin.PostAsJsonAsync("/api/Branch/Create", new Branch { Name = "Staff Branch" })).Content.ReadFromJsonAsync<Branch>())!;
        await admin.PostAsJsonAsync("/api/Staff/Create", new StaffRequest { FullName = "S", Email = "reports-staff@test.com", Password = "secret123", BranchId = branch.Id });
        var staff = _factory.Authed(await _factory.LoginAsync("reports-staff@test.com", "secret123"));

        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync(url)).StatusCode);
    }

    // ---------- Dashboard ----------

    [Fact]
    public async Task Dashboard_EmptyDatabase_ReturnsZeros()
    {
        _admin = await _factory.AdminClientAsync();

        var d = await GetJsonAsync("/api/Reports/Dashboard");

        Assert.Equal(0, d.GetProperty("totalOrders").GetInt32());
        Assert.Equal(0, d.GetProperty("pendingOrders").GetInt32());
        Assert.Equal(0m, d.GetProperty("totalSales").GetDecimal());
    }

    [Fact]
    public async Task Dashboard_CountsAllOrders_Pending_AndSalesOfCompletedOnly()
    {
        await SeedAsync();

        var d = await GetJsonAsync("/api/Reports/Dashboard");

        Assert.Equal(5, d.GetProperty("totalOrders").GetInt32());
        Assert.Equal(1, d.GetProperty("pendingOrders").GetInt32());
        Assert.Equal(45.00m, d.GetProperty("totalSales").GetDecimal()); // 25 + 10 + 10, not the cancelled or pending ones
    }

    // ---------- SalesPerBranch ----------

    [Fact]
    public async Task SalesPerBranch_ListsEveryBranch_WithCompletedOrdersAndSales()
    {
        await SeedAsync();

        var rows = (await GetJsonAsync("/api/Reports/SalesPerBranch")).EnumerateArray().ToList();

        Assert.Equal(3, rows.Count);
        Assert.Equal(["A Branch", "B Branch", "C Empty Branch"], rows.Select(r => r.GetProperty("branchName").GetString()!).ToArray());
        Assert.Equal(2, rows[0].GetProperty("orders").GetInt32());
        Assert.Equal(35.00m, rows[0].GetProperty("sales").GetDecimal());
        Assert.Equal(1, rows[1].GetProperty("orders").GetInt32());
        Assert.Equal(10.00m, rows[1].GetProperty("sales").GetDecimal());
        Assert.Equal(_branchEmpty.Id, rows[2].GetProperty("branchId").GetGuid());
        Assert.Equal(0, rows[2].GetProperty("orders").GetInt32());
        Assert.Equal(0m, rows[2].GetProperty("sales").GetDecimal());
    }

    // ---------- TopItems ----------

    [Fact]
    public async Task TopItems_RanksByQuantitySold_CountingCompletedOrdersOnly()
    {
        await SeedAsync();

        var rows = (await GetJsonAsync("/api/Reports/TopItems")).EnumerateArray().ToList();

        // completed: pizza 2 + 1 = 3 (30.00), juice 2 + 4 = 6 (15.00). The cancelled pizza and pending juice do not count.
        Assert.Equal(2, rows.Count);
        Assert.Equal("Juice", rows[0].GetProperty("menuItemName").GetString());
        Assert.Equal(6, rows[0].GetProperty("quantitySold").GetInt32());
        Assert.Equal(15.00m, rows[0].GetProperty("revenue").GetDecimal());
        Assert.Equal("Pizza", rows[1].GetProperty("menuItemName").GetString());
        Assert.Equal(3, rows[1].GetProperty("quantitySold").GetInt32());
        Assert.Equal(30.00m, rows[1].GetProperty("revenue").GetDecimal());
    }

    [Fact]
    public async Task TopItems_ReturnsAtMostFive_BestFirst()
    {
        _admin = await _factory.AdminClientAsync();
        _customer = await _factory.CustomerClientAsync("reports-top5@test.com");
        var branch = await CreateBranchAsync("Top Branch");
        var category = (await (await _admin.PostAsJsonAsync("/api/Category/Create", new Category { Name = "Many" })).Content.ReadFromJsonAsync<Category>())!;

        // 7 items, item N sold N times
        for (int n = 1; n <= 7; n++)
        {
            var item = await CreateItemAsync($"Item {n}", 1.00m, category.Id);
            await OrderAsync(branch, OrderStatus.Completed, (item, n));
        }

        var rows = (await GetJsonAsync("/api/Reports/TopItems")).EnumerateArray().ToList();

        Assert.Equal(5, rows.Count);
        Assert.Equal([7, 6, 5, 4, 3], rows.Select(r => r.GetProperty("quantitySold").GetInt32()).ToArray());
        Assert.Equal("Item 7", rows[0].GetProperty("menuItemName").GetString());
    }

    [Fact]
    public async Task TopItems_EmptyDatabase_ReturnsEmptyList()
    {
        _admin = await _factory.AdminClientAsync();
        Assert.Equal(0, (await GetJsonAsync("/api/Reports/TopItems")).GetArrayLength());
    }

    // ---------- OrdersByStatus ----------

    [Fact]
    public async Task OrdersByStatus_ListsEveryStatus_IncludingZeros()
    {
        await SeedAsync();

        var rows = (await GetJsonAsync("/api/Reports/OrdersByStatus")).EnumerateArray().ToList();

        Assert.Equal(["Pending", "Preparing", "Ready", "Completed", "Cancelled"], rows.Select(r => r.GetProperty("status").GetString()!).ToArray());
        Assert.Equal([1, 0, 0, 3, 1], rows.Select(r => r.GetProperty("count").GetInt32()).ToArray());
    }

    // ---------- From / To dates ----------

    [Fact]
    public async Task Reports_FromAfterTo_ReturnBadRequest()
    {
        _admin = await _factory.AdminClientAsync();
        foreach (var report in new[] { "SalesPerBranch", "TopItems", "OrdersByStatus" })
        {
            var res = await _admin.GetAsync($"/api/Reports/{report}?from=2026-12-10&to=2026-12-01");
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        }
    }

    [Fact]
    public async Task Reports_InvalidDate_ReturnBadRequest()
    {
        _admin = await _factory.AdminClientAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await _admin.GetAsync("/api/Reports/OrdersByStatus?from=not-a-date")).StatusCode);
    }

    [Fact]
    public async Task Reports_RangeContainingToday_IncludesTodaysOrders()
    {
        await SeedAsync();

        var status = await GetJsonAsync($"/api/Reports/OrdersByStatus?from={DaysFromToday(-1)}&to={DaysFromToday(1)}");
        var sameDay = await GetJsonAsync($"/api/Reports/OrdersByStatus?from={Today}&to={Today}"); // "to" is the whole day

        Assert.Equal(5, status.EnumerateArray().Sum(r => r.GetProperty("count").GetInt32()));
        Assert.Equal(5, sameDay.EnumerateArray().Sum(r => r.GetProperty("count").GetInt32()));
    }

    [Fact]
    public async Task Reports_RangeInTheFutureOrPast_ReturnsNothing()
    {
        await SeedAsync();

        var future = await GetJsonAsync($"/api/Reports/OrdersByStatus?from={DaysFromToday(1)}");
        var past = await GetJsonAsync($"/api/Reports/OrdersByStatus?to={DaysFromToday(-1)}");
        var futureTop = await GetJsonAsync($"/api/Reports/TopItems?from={DaysFromToday(1)}");
        var pastSales = (await GetJsonAsync($"/api/Reports/SalesPerBranch?to={DaysFromToday(-1)}")).EnumerateArray().ToList();

        Assert.Equal(0, future.EnumerateArray().Sum(r => r.GetProperty("count").GetInt32()));
        Assert.Equal(0, past.EnumerateArray().Sum(r => r.GetProperty("count").GetInt32()));
        Assert.Equal(0, futureTop.GetArrayLength());
        Assert.All(pastSales, r => Assert.Equal(0m, r.GetProperty("sales").GetDecimal())); // branches still listed, with zeros
    }

    [Fact]
    public async Task Reports_DateRange_IsInclusiveOfWholeFirstAndLastDay()
    {
        _admin = await _factory.AdminClientAsync();
        _customer = await _factory.CustomerClientAsync("reports-dates@test.com");
        var branch = await CreateBranchAsync("Dates Branch");
        var category = (await (await _admin.PostAsJsonAsync("/api/Category/Create", new Category { Name = "Dates" })).Content.ReadFromJsonAsync<Category>())!;
        var item = await CreateItemAsync("Dated Dish", 5.00m, category.Id);

        var beforeRange = await OrderAsync(branch, OrderStatus.Completed, (item, 1));
        var firstMoment = await OrderAsync(branch, OrderStatus.Completed, (item, 1));
        var lastMoment = await OrderAsync(branch, OrderStatus.Completed, (item, 1));
        var afterRange = await OrderAsync(branch, OrderStatus.Completed, (item, 1));
        SetOrderDate(beforeRange, new DateTime(2026, 1, 14, 23, 59, 59, DateTimeKind.Utc));
        SetOrderDate(firstMoment, new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc));
        SetOrderDate(lastMoment, new DateTime(2026, 1, 16, 23, 59, 59, DateTimeKind.Utc));
        SetOrderDate(afterRange, new DateTime(2026, 1, 17, 0, 0, 0, DateTimeKind.Utc));

        var sales = (await GetJsonAsync("/api/Reports/SalesPerBranch?from=2026-01-15&to=2026-01-16")).EnumerateArray().Single();
        var items = (await GetJsonAsync("/api/Reports/TopItems?from=2026-01-15&to=2026-01-16")).EnumerateArray().Single();

        Assert.Equal(2, sales.GetProperty("orders").GetInt32());
        Assert.Equal(10.00m, sales.GetProperty("sales").GetDecimal());
        Assert.Equal(2, items.GetProperty("quantitySold").GetInt32());

        // only "from": that day and everything after it
        var fromOnly = (await GetJsonAsync("/api/Reports/SalesPerBranch?from=2026-01-16")).EnumerateArray().Single();
        Assert.Equal(2, fromOnly.GetProperty("orders").GetInt32());

        // only "to": that day and everything before it
        var toOnly = (await GetJsonAsync("/api/Reports/SalesPerBranch?to=2026-01-15")).EnumerateArray().Single();
        Assert.Equal(2, toOnly.GetProperty("orders").GetInt32());
    }
}
