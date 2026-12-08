using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using RMSWebApi.Models;

namespace RMSWebApi.Tests;

// The same test API, but with LOW limits so we can reach them quickly
public class StrictLimitsFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("RateLimits:GlobalPerMinute", "20");
        builder.UseSetting("RateLimits:OrdersPerMinute", "3");
    }
}

public class RateLimitTests : IClassFixture<StrictLimitsFactory>
{
    private readonly StrictLimitsFactory _factory;
    public RateLimitTests(StrictLimitsFactory factory) => _factory = factory;

    [Fact]
    public async Task GlobalLimit_TooManyRequestsFromOneUser_Returns429()
    {
        var customer = await _factory.CustomerClientAsync("global-limit@test.com");

        // the first 20 requests in the minute are allowed
        for (int i = 0; i < 20; i++)
        {
            var ok = await customer.GetAsync("/api/Branch/GetAll");
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        }

        // the 21st is refused, with a "Retry-After" telling how long to wait
        var blocked = await customer.GetAsync("/api/Branch/GetAll");
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.NotNull(blocked.Headers.RetryAfter);
    }

    [Fact]
    public async Task OrdersLimit_FourthCheckoutInAMinute_Returns429()
    {
        // a branch, a category and a menu item to order
        var admin = await _factory.AdminClientAsync();
        var branch = (await (await admin.PostAsJsonAsync("/api/Branch/Create",
            new Branch { Name = "Limit branch" })).Content.ReadFromJsonAsync<Branch>())!;
        var category = (await (await admin.PostAsJsonAsync("/api/Category/Create",
            new Category { Name = "Limit category" })).Content.ReadFromJsonAsync<Category>())!;
        var item = (await (await admin.PostAsJsonAsync("/api/MenuItem/Create",
            new MenuItem { Name = "Limit burger", Price = 5m, CategoryId = category.Id })).Content.ReadFromJsonAsync<MenuItem>())!;

        _factory.SetStock(branch.Id, item.Id, 100);   // ← add this line

        var customer = await _factory.CustomerClientAsync("orders-limit@test.com");
        var order = new { branchId = branch.Id, items = new[] { new { menuItemId = item.Id, quantity = 1 } } };

        // 3 orders in a minute are fine
        for (int i = 0; i < 3; i++)
        {
            var ok = await customer.PostAsJsonAsync("/api/Order/Checkout", order);
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        }

        // the 4th is refused
        var blocked = await customer.PostAsJsonAsync("/api/Order/Checkout", order);
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
    }
}