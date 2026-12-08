using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RMSWebApi.Models;

namespace RMSWebApi.Tests;

public class OrderTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public OrderTests(ApiFactory factory) => _factory = factory;

    // a branch, a category and two menu items (Pizza 10.00, Juice 2.50)
    private record Setup(Branch Branch, MenuItem Pizza, MenuItem Juice);

    private async Task<Setup> SetupAsync(HttpClient admin, string tag)
    {
        var branch = (await (await admin.PostAsJsonAsync("/api/Branch/Create", new Branch { Name = $"Branch {tag}" })).Content.ReadFromJsonAsync<Branch>())!;
        var category = (await (await admin.PostAsJsonAsync("/api/Category/Create", new Category { Name = $"Category {tag}" })).Content.ReadFromJsonAsync<Category>())!;
        var pizza = (await (await admin.PostAsJsonAsync("/api/MenuItem/Create",
            new MenuItem { Name = $"Pizza {tag}", Price = 10.00m, CategoryId = category.Id })).Content.ReadFromJsonAsync<MenuItem>())!;
        var juice = (await (await admin.PostAsJsonAsync("/api/MenuItem/Create",
            new MenuItem { Name = $"Juice {tag}", Price = 2.50m, CategoryId = category.Id })).Content.ReadFromJsonAsync<MenuItem>())!;
        _factory.SetStock(branch.Id, pizza.Id, 100);
        _factory.SetStock(branch.Id, juice.Id, 100);
        return new Setup(branch, pizza, juice);
    }

    private async Task<HttpClient> StaffClientAsync(HttpClient admin, Guid branchId, string email)
    {
        var res = await admin.PostAsJsonAsync("/api/Staff/Create", new StaffRequest
        {
            FullName = "Order Staff", Email = email, Password = "secret123", BranchId = branchId
        });
        res.EnsureSuccessStatusCode();
        return _factory.Authed(await _factory.LoginAsync(email, "secret123"));
    }

    private static Task<HttpResponseMessage> CheckoutAsync(HttpClient client, Guid branchId, params (Guid MenuItemId, int Quantity)[] lines) =>
        client.PostAsJsonAsync("/api/Order/Checkout", new
        {
            branchId,
            items = lines.Select(l => new { menuItemId = l.MenuItemId, quantity = l.Quantity, specialInstructions = "no onions" }).ToArray()
        });

    private static async Task<JsonElement> PlaceOrderAsync(HttpClient customer, Guid branchId, params (Guid, int)[] lines)
    {
        var res = await CheckoutAsync(customer, branchId, lines);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    // ---------- Checkout ----------

    [Fact]
    public async Task Checkout_Anonymous_ReturnsUnauthorized()
    {
        var res = await CheckoutAsync(_factory.CreateClient(), Guid.NewGuid(), (Guid.NewGuid(), 1));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Checkout_AsAdmin_ReturnsForbidden()
    {
        var admin = await _factory.AdminClientAsync();
        var res = await CheckoutAsync(admin, Guid.NewGuid(), (Guid.NewGuid(), 1));
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Checkout_SavesOrderAndItems_WithPricesFromTheDatabase()
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, "co1");
        var customer = await _factory.CustomerClientAsync("co1@test.com");

        var res = await CheckoutAsync(customer, s.Branch.Id, (s.Pizza.Id, 2), (s.Juice.Id, 3));

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var order = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.NotEqual(Guid.Empty, order.GetProperty("id").GetGuid());
        Assert.Equal("Pending", order.GetProperty("status").GetString());
        Assert.Equal(s.Branch.Id, order.GetProperty("branchId").GetGuid());
        Assert.Equal("Test Customer", order.GetProperty("customerName").GetString());
        Assert.Equal(27.50m, order.GetProperty("totalAmount").GetDecimal()); // 2 x 10.00 + 3 x 2.50

        var items = order.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(2, items.Count);
        var pizza = items.Single(i => i.GetProperty("menuItemId").GetGuid() == s.Pizza.Id);
        Assert.Equal(10.00m, pizza.GetProperty("unitPrice").GetDecimal());
        Assert.Equal(2, pizza.GetProperty("quantity").GetInt32());
        Assert.Equal("no onions", pizza.GetProperty("specialInstructions").GetString());
        Assert.Equal(s.Pizza.Name, pizza.GetProperty("menuItemName").GetString());
    }

    [Fact]
    public async Task Checkout_IgnoresPricesSentByTheClient()
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, "co2");
        var customer = await _factory.CustomerClientAsync("co2@test.com");

        var res = await customer.PostAsJsonAsync("/api/Order/Checkout", new
        {
            branchId = s.Branch.Id,
            totalAmount = 0.01m,
            items = new[] { new { menuItemId = s.Pizza.Id, quantity = 1, unitPrice = 0.01m, price = 0.01m } }
        });

        var order = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(10.00m, order.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(10.00m, order.GetProperty("items")[0].GetProperty("unitPrice").GetDecimal());
    }

    [Fact]
    public async Task Checkout_KeepsThePriceFromTheTimeOfTheOrder_WhenTheMenuPriceChangesLater()
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, "co3");
        var customer = await _factory.CustomerClientAsync("co3@test.com");
        var order = await PlaceOrderAsync(customer, s.Branch.Id, (s.Pizza.Id, 1));

        s.Pizza.Price = 99m;
        s.Pizza.Category = null;
        (await admin.PutAsJsonAsync("/api/MenuItem/Update", s.Pizza)).EnsureSuccessStatusCode();

        var fetched = await customer.GetFromJsonAsync<JsonElement>($"/api/Order/GetMineById/{order.GetProperty("id").GetGuid()}");
        Assert.Equal(10.00m, fetched.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(10.00m, fetched.GetProperty("items")[0].GetProperty("unitPrice").GetDecimal());
    }

    [Fact]
    public async Task Checkout_NoItems_ReturnsBadRequest()
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, "co4");
        var customer = await _factory.CustomerClientAsync("co4@test.com");

        Assert.Equal(HttpStatusCode.BadRequest, (await CheckoutAsync(customer, s.Branch.Id)).StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public async Task Checkout_QuantityBelowOne_ReturnsBadRequest(int quantity)
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, $"co5{quantity}");
        var customer = await _factory.CustomerClientAsync($"co5{quantity}@test.com");

        Assert.Equal(HttpStatusCode.BadRequest, (await CheckoutAsync(customer, s.Branch.Id, (s.Pizza.Id, quantity))).StatusCode);
    }

    [Fact]
    public async Task Checkout_UnknownBranch_ReturnsBadRequest()
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, "co6");
        var customer = await _factory.CustomerClientAsync("co6@test.com");

        Assert.Equal(HttpStatusCode.BadRequest, (await CheckoutAsync(customer, Guid.NewGuid(), (s.Pizza.Id, 1))).StatusCode);
    }

    [Fact]
    public async Task Checkout_UnknownMenuItem_ReturnsBadRequest()
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, "co7");
        var customer = await _factory.CustomerClientAsync("co7@test.com");

        Assert.Equal(HttpStatusCode.BadRequest, (await CheckoutAsync(customer, s.Branch.Id, (Guid.NewGuid(), 1))).StatusCode);
    }

    [Fact]
    public async Task Checkout_UnavailableItem_ReturnsBadRequest_AndSavesNothing()
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, "co8");
        s.Juice.IsAvailable = false;
        s.Juice.Category = null;
        (await admin.PutAsJsonAsync("/api/MenuItem/Update", s.Juice)).EnsureSuccessStatusCode();
        var customer = await _factory.CustomerClientAsync("co8@test.com");

        // one good line and one unavailable line: the whole order is refused
        var res = await CheckoutAsync(customer, s.Branch.Id, (s.Pizza.Id, 1), (s.Juice.Id, 1));

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var mine = await customer.GetFromJsonAsync<JsonElement>("/api/Order/GetMine");
        Assert.Equal(0, mine.GetArrayLength());
    }

    // ---------- GetMine / GetMineById ----------

    [Fact]
    public async Task GetMine_Anonymous_ReturnsUnauthorized()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/Order/GetMine")).StatusCode);
    }

    [Fact]
    public async Task GetMine_AsAdmin_ReturnsForbidden()
    {
        var admin = await _factory.AdminClientAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/Order/GetMine")).StatusCode);
    }

    [Fact]
    public async Task GetMine_ReturnsOnlyOwnOrders_NewestFirst()
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, "gm1");
        var me = await _factory.CustomerClientAsync("gm1-me@test.com");
        var other = await _factory.CustomerClientAsync("gm1-other@test.com");

        var first = await PlaceOrderAsync(me, s.Branch.Id, (s.Pizza.Id, 1));
        await Task.Delay(20);
        var second = await PlaceOrderAsync(me, s.Branch.Id, (s.Juice.Id, 1));
        var othersOrder = await PlaceOrderAsync(other, s.Branch.Id, (s.Pizza.Id, 5));

        var mine = (await me.GetFromJsonAsync<JsonElement>("/api/Order/GetMine")).EnumerateArray().ToList();

        Assert.Equal(2, mine.Count);
        Assert.Equal(second.GetProperty("id").GetGuid(), mine[0].GetProperty("id").GetGuid());
        Assert.Equal(first.GetProperty("id").GetGuid(), mine[1].GetProperty("id").GetGuid());
        Assert.DoesNotContain(mine, o => o.GetProperty("id").GetGuid() == othersOrder.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task GetMineById_OwnOrder_ReturnsItWithItems()
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, "gmb1");
        var me = await _factory.CustomerClientAsync("gmb1@test.com");
        var order = await PlaceOrderAsync(me, s.Branch.Id, (s.Pizza.Id, 2));

        var res = await me.GetAsync($"/api/Order/GetMineById/{order.GetProperty("id").GetGuid()}");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var fetched = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, fetched.GetProperty("items").GetArrayLength());
        Assert.Equal(20.00m, fetched.GetProperty("totalAmount").GetDecimal());
    }

    [Fact]
    public async Task GetMineById_SomeoneElsesOrder_ReturnsNotFound()
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, "gmb2");
        var owner = await _factory.CustomerClientAsync("gmb2-owner@test.com");
        var intruder = await _factory.CustomerClientAsync("gmb2-intruder@test.com");
        var order = await PlaceOrderAsync(owner, s.Branch.Id, (s.Pizza.Id, 1));

        var res = await intruder.GetAsync($"/api/Order/GetMineById/{order.GetProperty("id").GetGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task GetMineById_UnknownId_ReturnsNotFound()
    {
        var me = await _factory.CustomerClientAsync("gmb3@test.com");
        Assert.Equal(HttpStatusCode.NotFound, (await me.GetAsync($"/api/Order/GetMineById/{Guid.NewGuid()}")).StatusCode);
    }

    // ---------- GetAll (staff: own branch, admin: all) ----------

    [Fact]
    public async Task GetAll_Anonymous_ReturnsUnauthorized()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/Order/GetAll")).StatusCode);
    }

    [Fact]
    public async Task GetAll_AsCustomer_ReturnsForbidden()
    {
        var me = await _factory.CustomerClientAsync("ga1@test.com");
        Assert.Equal(HttpStatusCode.Forbidden, (await me.GetAsync("/api/Order/GetAll")).StatusCode);
    }

    [Fact]
    public async Task GetAll_AsAdmin_SeesOrdersOfEveryBranch()
    {
        var admin = await _factory.AdminClientAsync();
        var a = await SetupAsync(admin, "ga2a");
        var b = await SetupAsync(admin, "ga2b");
        var customer = await _factory.CustomerClientAsync("ga2@test.com");
        var orderA = await PlaceOrderAsync(customer, a.Branch.Id, (a.Pizza.Id, 1));
        var orderB = await PlaceOrderAsync(customer, b.Branch.Id, (b.Pizza.Id, 1));

        var all = (await admin.GetFromJsonAsync<JsonElement>("/api/Order/GetAll")).EnumerateArray().Select(o => o.GetProperty("id").GetGuid()).ToList();

        Assert.Contains(orderA.GetProperty("id").GetGuid(), all);
        Assert.Contains(orderB.GetProperty("id").GetGuid(), all);
    }

    [Fact]
    public async Task GetAll_AsStaff_SeesOnlyOrdersOfTheirOwnBranch()
    {
        var admin = await _factory.AdminClientAsync();
        var a = await SetupAsync(admin, "ga3a");
        var b = await SetupAsync(admin, "ga3b");
        var staffA = await StaffClientAsync(admin, a.Branch.Id, "ga3-staff@test.com");
        var customer = await _factory.CustomerClientAsync("ga3@test.com");
        var orderA = await PlaceOrderAsync(customer, a.Branch.Id, (a.Pizza.Id, 1));
        var orderB = await PlaceOrderAsync(customer, b.Branch.Id, (b.Pizza.Id, 1));

        var seen = (await staffA.GetFromJsonAsync<JsonElement>("/api/Order/GetAll")).EnumerateArray().ToList();

        Assert.Contains(seen, o => o.GetProperty("id").GetGuid() == orderA.GetProperty("id").GetGuid());
        Assert.DoesNotContain(seen, o => o.GetProperty("id").GetGuid() == orderB.GetProperty("id").GetGuid());
        Assert.All(seen, o => Assert.Equal(a.Branch.Id, o.GetProperty("branchId").GetGuid()));
    }

    // ---------- Get/{id} ----------

    [Fact]
    public async Task Get_AsCustomer_ReturnsForbidden()
    {
        var me = await _factory.CustomerClientAsync("g1@test.com");
        Assert.Equal(HttpStatusCode.Forbidden, (await me.GetAsync($"/api/Order/Get/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Get_AsAdmin_ReturnsAnyOrder_AndUnknownIdIsNotFound()
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, "g2");
        var customer = await _factory.CustomerClientAsync("g2@test.com");
        var order = await PlaceOrderAsync(customer, s.Branch.Id, (s.Pizza.Id, 1));

        var res = await admin.GetAsync($"/api/Order/Get/{order.GetProperty("id").GetGuid()}");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(s.Branch.Name, (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("branchName").GetString());

        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/Order/Get/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Get_AsStaff_OwnBranchOk_OtherBranchNotFound()
    {
        var admin = await _factory.AdminClientAsync();
        var a = await SetupAsync(admin, "g3a");
        var b = await SetupAsync(admin, "g3b");
        var staffA = await StaffClientAsync(admin, a.Branch.Id, "g3-staff@test.com");
        var customer = await _factory.CustomerClientAsync("g3@test.com");
        var orderA = await PlaceOrderAsync(customer, a.Branch.Id, (a.Pizza.Id, 1));
        var orderB = await PlaceOrderAsync(customer, b.Branch.Id, (b.Pizza.Id, 1));

        Assert.Equal(HttpStatusCode.OK, (await staffA.GetAsync($"/api/Order/Get/{orderA.GetProperty("id").GetGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await staffA.GetAsync($"/api/Order/Get/{orderB.GetProperty("id").GetGuid()}")).StatusCode);
    }

    // ---------- UpdateStatus ----------

    private static Task<HttpResponseMessage> SetStatusAsync(HttpClient client, Guid orderId, string status) =>
        client.PutAsJsonAsync($"/api/Order/UpdateStatus/{orderId}", new UpdateStatusRequest { Status = status });

    [Fact]
    public async Task UpdateStatus_Anonymous_ReturnsUnauthorized()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await SetStatusAsync(_factory.CreateClient(), Guid.NewGuid(), "Preparing")).StatusCode);
    }

    [Fact]
    public async Task UpdateStatus_AsCustomer_ReturnsForbidden()
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, "us1");
        var me = await _factory.CustomerClientAsync("us1@test.com");
        var order = await PlaceOrderAsync(me, s.Branch.Id, (s.Pizza.Id, 1));

        var res = await SetStatusAsync(me, order.GetProperty("id").GetGuid(), "Cancelled");

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task UpdateStatus_AsAdmin_ChangesStatus_AndCustomerSeesIt()
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, "us2");
        var me = await _factory.CustomerClientAsync("us2@test.com");
        var orderId = (await PlaceOrderAsync(me, s.Branch.Id, (s.Pizza.Id, 1))).GetProperty("id").GetGuid();

        var res = await SetStatusAsync(admin, orderId, "Preparing");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("Preparing", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        var seen = await me.GetFromJsonAsync<JsonElement>($"/api/Order/GetMineById/{orderId}");
        Assert.Equal("Preparing", seen.GetProperty("status").GetString());
    }

    [Fact]
    public async Task UpdateStatus_IsCaseInsensitive_AndStoresTheStandardName()
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, "us3");
        var me = await _factory.CustomerClientAsync("us3@test.com");
        var orderId = (await PlaceOrderAsync(me, s.Branch.Id, (s.Pizza.Id, 1))).GetProperty("id").GetGuid();

        var res = await SetStatusAsync(admin, orderId, "  ready ");

        Assert.Equal("Ready", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
    }

    [Fact]
    public async Task UpdateStatus_UnknownStatus_ReturnsBadRequest_AndKeepsOldStatus()
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, "us4");
        var me = await _factory.CustomerClientAsync("us4@test.com");
        var orderId = (await PlaceOrderAsync(me, s.Branch.Id, (s.Pizza.Id, 1))).GetProperty("id").GetGuid();

        var res = await SetStatusAsync(admin, orderId, "Teleported");

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var seen = await me.GetFromJsonAsync<JsonElement>($"/api/Order/GetMineById/{orderId}");
        Assert.Equal("Pending", seen.GetProperty("status").GetString());
    }

    [Fact]
    public async Task UpdateStatus_UnknownOrder_ReturnsNotFound()
    {
        var admin = await _factory.AdminClientAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await SetStatusAsync(admin, Guid.NewGuid(), "Preparing")).StatusCode);
    }

    [Theory]
    [InlineData("Completed")]
    [InlineData("Cancelled")]
    public async Task UpdateStatus_FinalOrder_CannotChangeAnymore(string finalStatus)
    {
        var admin = await _factory.AdminClientAsync();
        var s = await SetupAsync(admin, $"us5{finalStatus}");
        var me = await _factory.CustomerClientAsync($"us5{finalStatus}@test.com");
        var orderId = (await PlaceOrderAsync(me, s.Branch.Id, (s.Pizza.Id, 1))).GetProperty("id").GetGuid();
        (await SetStatusAsync(admin, orderId, finalStatus)).EnsureSuccessStatusCode();

        var res = await SetStatusAsync(admin, orderId, "Pending");

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var seen = await me.GetFromJsonAsync<JsonElement>($"/api/Order/GetMineById/{orderId}");
        Assert.Equal(finalStatus, seen.GetProperty("status").GetString());
    }

    [Fact]
    public async Task UpdateStatus_AsStaff_OwnBranchOk_OtherBranchNotFound()
    {
        var admin = await _factory.AdminClientAsync();
        var a = await SetupAsync(admin, "us6a");
        var b = await SetupAsync(admin, "us6b");
        var staffA = await StaffClientAsync(admin, a.Branch.Id, "us6-staff@test.com");
        var customer = await _factory.CustomerClientAsync("us6@test.com");
        var orderA = (await PlaceOrderAsync(customer, a.Branch.Id, (a.Pizza.Id, 1))).GetProperty("id").GetGuid();
        var orderB = (await PlaceOrderAsync(customer, b.Branch.Id, (b.Pizza.Id, 1))).GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.OK, (await SetStatusAsync(staffA, orderA, "Preparing")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SetStatusAsync(staffA, orderB, "Preparing")).StatusCode);

        // and the other branch's order was really not touched
        var untouched = await admin.GetFromJsonAsync<JsonElement>($"/api/Order/Get/{orderB}");
        Assert.Equal("Pending", untouched.GetProperty("status").GetString());
    }
}
