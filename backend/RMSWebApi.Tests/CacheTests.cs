using System.Net.Http.Json;
using RMSWebApi.Models;

namespace RMSWebApi.Tests;

public class CacheTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public CacheTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Menu_AfterPriceChange_ShowsNewPriceImmediately()
    {
        var admin = await _factory.AdminClientAsync();
        var visitor = _factory.CreateClient();

        var category = (await (await admin.PostAsJsonAsync("/api/Category/Create",
            new Category { Name = "Cache drinks" })).Content.ReadFromJsonAsync<Category>())!;
        var item = (await (await admin.PostAsJsonAsync("/api/MenuItem/Create",
            new MenuItem { Name = "Cache juice", Price = 5m, CategoryId = category.Id })).Content.ReadFromJsonAsync<MenuItem>())!;

        // 1. a visitor reads the menu: now it is in the cache, with price 5
        var before = await visitor.GetFromJsonAsync<List<MenuItem>>("/api/MenuItem/GetAvailable");
        Assert.Equal(5m, before!.Single(m => m.Id == item.Id).Price);

        // 2. the admin changes the price
        item.Price = 9m;
        (await admin.PutAsJsonAsync("/api/MenuItem/Update", item)).EnsureSuccessStatusCode();

        // 3. the very next read shows 9 (the change cleared the cache)
        var after = await visitor.GetFromJsonAsync<List<MenuItem>>("/api/MenuItem/GetAvailable");
        Assert.Equal(9m, after!.Single(m => m.Id == item.Id).Price);
    }

    [Fact]
    public async Task Menu_ItemMadeUnavailable_DisappearsImmediately()
    {
        var admin = await _factory.AdminClientAsync();
        var visitor = _factory.CreateClient();

        var category = (await (await admin.PostAsJsonAsync("/api/Category/Create",
            new Category { Name = "Cache food" })).Content.ReadFromJsonAsync<Category>())!;
        var item = (await (await admin.PostAsJsonAsync("/api/MenuItem/Create",
            new MenuItem { Name = "Cache fish", Price = 7m, CategoryId = category.Id })).Content.ReadFromJsonAsync<MenuItem>())!;

        var before = await visitor.GetFromJsonAsync<List<MenuItem>>("/api/MenuItem/GetAvailable");
        Assert.Contains(before!, m => m.Id == item.Id);

        // "no more fish today"
        item.IsAvailable = false;
        (await admin.PutAsJsonAsync("/api/MenuItem/Update", item)).EnsureSuccessStatusCode();

        var after = await visitor.GetFromJsonAsync<List<MenuItem>>("/api/MenuItem/GetAvailable");
        Assert.DoesNotContain(after!, m => m.Id == item.Id);
    }

    [Fact]
    public async Task Branches_AfterCreate_NewBranchShowsImmediately()
    {
        var admin = await _factory.AdminClientAsync();
        var visitor = _factory.CreateClient();

        // fill the cache
        await visitor.GetFromJsonAsync<List<Branch>>("/api/Branch/GetAll");

        var branch = (await (await admin.PostAsJsonAsync("/api/Branch/Create",
            new Branch { Name = "Cache branch" })).Content.ReadFromJsonAsync<Branch>())!;

        var after = await visitor.GetFromJsonAsync<List<Branch>>("/api/Branch/GetAll");
        Assert.Contains(after!, b => b.Id == branch.Id);
    }
}