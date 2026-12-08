using System.Net;
using System.Net.Http.Json;
using RMSWebApi.Models;

namespace RMSWebApi.Tests;

public class StockTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public StockTests(ApiFactory factory) => _factory = factory;

    private record StockRow(Guid MenuItemId, string MenuItemName, int Quantity);

    // a branch and one menu item (a burger)
    private static async Task<(Branch Branch, MenuItem Burger)> SetupAsync(HttpClient admin, string tag)
    {
        var branch = (await (await admin.PostAsJsonAsync("/api/Branch/Create",
            new Branch { Name = $"Stock branch {tag}" })).Content.ReadFromJsonAsync<Branch>())!;
        var category = (await (await admin.PostAsJsonAsync("/api/Category/Create",
            new Category { Name = $"Stock category {tag}" })).Content.ReadFromJsonAsync<Category>())!;
        var burger = (await (await admin.PostAsJsonAsync("/api/MenuItem/Create",
            new MenuItem { Name = $"Burger {tag}", Price = 6m, CategoryId = category.Id })).Content.ReadFromJsonAsync<MenuItem>())!;
        return (branch, burger);
    }

    private static Task<HttpResponseMessage> OrderAsync(HttpClient customer, Guid branchId, Guid menuItemId, int quantity) =>
        customer.PostAsJsonAsync("/api/Order/Checkout", new
        {
            branchId,
            items = new[] { new { menuItemId, quantity } }
        });

    private static async Task<int> PortionsAsync(HttpClient client, Guid branchId, Guid menuItemId)
    {
        var rows = await client.GetFromJsonAsync<List<StockRow>>($"/api/Stock/GetForBranch/{branchId}");
        return rows!.Single(r => r.MenuItemId == menuItemId).Quantity;
    }

    [Fact]
    public async Task Checkout_EnoughStock_SubtractsThePortions()
    {
        var admin = await _factory.AdminClientAsync();
        var (branch, burger) = await SetupAsync(admin, "s1");
        (await admin.PutAsJsonAsync("/api/Stock/Set",
            new StockRequest { BranchId = branch.Id, MenuItemId = burger.Id, Quantity = 5 })).EnsureSuccessStatusCode();
        var customer = await _factory.CustomerClientAsync("stock1@test.com");

        var res = await OrderAsync(customer, branch.Id, burger.Id, 2);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(3, await PortionsAsync(customer, branch.Id, burger.Id));   // 5 - 2
    }

    [Fact]
    public async Task Checkout_MoreThanInStock_IsRefused_AndNothingChanges()
    {
        var admin = await _factory.AdminClientAsync();
        var (branch, burger) = await SetupAsync(admin, "s2");
        (await admin.PutAsJsonAsync("/api/Stock/Set",
            new StockRequest { BranchId = branch.Id, MenuItemId = burger.Id, Quantity = 2 })).EnsureSuccessStatusCode();
        var customer = await _factory.CustomerClientAsync("stock2@test.com");

        var res = await OrderAsync(customer, branch.Id, burger.Id, 3);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains("only 2", await res.Content.ReadAsStringAsync());
        Assert.Equal(2, await PortionsAsync(customer, branch.Id, burger.Id));   // unchanged
    }

    [Fact]
    public async Task Checkout_StockIsPerBranch()
    {
        var admin = await _factory.AdminClientAsync();
        var (branchA, burger) = await SetupAsync(admin, "s3");
        var branchB = (await (await admin.PostAsJsonAsync("/api/Branch/Create",
            new Branch { Name = "Stock branch s3-B" })).Content.ReadFromJsonAsync<Branch>())!;
        (await admin.PutAsJsonAsync("/api/Stock/Set",
            new StockRequest { BranchId = branchA.Id, MenuItemId = burger.Id, Quantity = 5 })).EnsureSuccessStatusCode();
        var customer = await _factory.CustomerClientAsync("stock3@test.com");

        // branch B has no stock for this burger
        var atB = await OrderAsync(customer, branchB.Id, burger.Id, 1);
        Assert.Equal(HttpStatusCode.BadRequest, atB.StatusCode);
        Assert.Contains("out of stock", await atB.Content.ReadAsStringAsync());

        // branch A has 5
        var atA = await OrderAsync(customer, branchA.Id, burger.Id, 1);
        Assert.Equal(HttpStatusCode.OK, atA.StatusCode);
    }

    [Fact]
    public async Task StockSet_AsCustomer_IsForbidden_AndNegativeIsRefused()
    {
        var admin = await _factory.AdminClientAsync();
        var (branch, burger) = await SetupAsync(admin, "s4");
        var customer = await _factory.CustomerClientAsync("stock4@test.com");

        var asCustomer = await customer.PutAsJsonAsync("/api/Stock/Set",
            new StockRequest { BranchId = branch.Id, MenuItemId = burger.Id, Quantity = 50 });
        Assert.Equal(HttpStatusCode.Forbidden, asCustomer.StatusCode);

        var negative = await admin.PutAsJsonAsync("/api/Stock/Set",
            new StockRequest { BranchId = branch.Id, MenuItemId = burger.Id, Quantity = -1 });
        Assert.Equal(HttpStatusCode.BadRequest, negative.StatusCode);
    }
}