using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using RMSWebApi.Data;
using RMSWebApi.Models;

namespace RMSWebApi.Tests;

public class CategoryTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public CategoryTests(ApiFactory factory) => _factory = factory;

    private static async Task<Category> CreateAsync(HttpClient admin, string name)
    {
        var res = await admin.PostAsJsonAsync("/api/Category/Create", new Category { Name = name });
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<Category>())!;
    }

    [Fact]
    public async Task Create_Anonymous_ReturnsUnauthorized()
    {
        var res = await _factory.CreateClient().PostAsJsonAsync("/api/Category/Create", new Category { Name = "Drinks" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Create_AsCustomer_ReturnsForbidden()
    {
        var customer = await _factory.CustomerClientAsync("cat-cust@test.com");
        var res = await customer.PostAsJsonAsync("/api/Category/Create", new Category { Name = "Drinks" });
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Create_AsAdmin_ReturnsCategoryWithGuidId()
    {
        var admin = await _factory.AdminClientAsync();
        var category = await CreateAsync(admin, "Starters");
        Assert.NotEqual(Guid.Empty, category.Id);
        Assert.Equal("Starters", category.Name);
    }

    [Fact]
    public async Task Create_IgnoresIdSentByClient()
    {
        var admin = await _factory.AdminClientAsync();
        var sent = new Category { Id = Guid.NewGuid(), Name = "Own Id" };
        var created = await (await admin.PostAsJsonAsync("/api/Category/Create", sent)).Content.ReadFromJsonAsync<Category>();
        Assert.NotEqual(sent.Id, created!.Id);
    }

    [Fact]
    public async Task Create_EmptyName_ReturnsBadRequest()
    {
        var admin = await _factory.AdminClientAsync();
        var res = await admin.PostAsJsonAsync("/api/Category/Create", new Category { Name = "" });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task GetAll_Anonymous_ListsCreatedCategories()
    {
        var admin = await _factory.AdminClientAsync();
        await CreateAsync(admin, "Mains");

        var res = await _factory.CreateClient().GetAsync("/api/Category/GetAll");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Contains((await res.Content.ReadFromJsonAsync<List<Category>>())!, c => c.Name == "Mains");
    }

    [Fact]
    public async Task Get_ExistingId_ReturnsCategory()
    {
        var admin = await _factory.AdminClientAsync();
        var created = await CreateAsync(admin, "Desserts");

        var res = await _factory.CreateClient().GetAsync($"/api/Category/Get/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("Desserts", (await res.Content.ReadFromJsonAsync<Category>())!.Name);
    }

    [Fact]
    public async Task Get_UnknownId_ReturnsNotFound()
    {
        var res = await _factory.CreateClient().GetAsync($"/api/Category/Get/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task Update_Anonymous_ReturnsUnauthorized()
    {
        var res = await _factory.CreateClient().PutAsJsonAsync("/api/Category/Update", new Category { Id = Guid.NewGuid(), Name = "x" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Update_AsCustomer_ReturnsForbidden()
    {
        var customer = await _factory.CustomerClientAsync("cat-upd-cust@test.com");
        var res = await customer.PutAsJsonAsync("/api/Category/Update", new Category { Id = Guid.NewGuid(), Name = "x" });
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Update_AsAdmin_ChangesName()
    {
        var admin = await _factory.AdminClientAsync();
        var created = await CreateAsync(admin, "Before");
        created.Name = "After";

        var res = await admin.PutAsJsonAsync("/api/Category/Update", created);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("After", (await res.Content.ReadFromJsonAsync<Category>())!.Name);
        var fetched = await _factory.CreateClient().GetFromJsonAsync<Category>($"/api/Category/Get/{created.Id}");
        Assert.Equal("After", fetched!.Name);
    }

    [Fact]
    public async Task Update_UnknownId_ReturnsNotFound()
    {
        var admin = await _factory.AdminClientAsync();
        var res = await admin.PutAsJsonAsync("/api/Category/Update", new Category { Id = Guid.NewGuid(), Name = "Ghost" });
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task Update_EmptyName_ReturnsBadRequest()
    {
        var admin = await _factory.AdminClientAsync();
        var created = await CreateAsync(admin, "Keep Me");
        created.Name = "";

        var res = await admin.PutAsJsonAsync("/api/Category/Update", created);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var fetched = await admin.GetFromJsonAsync<Category>($"/api/Category/Get/{created.Id}");
        Assert.Equal("Keep Me", fetched!.Name);
    }

    [Fact]
    public async Task Delete_Anonymous_ReturnsUnauthorized()
    {
        var res = await _factory.CreateClient().DeleteAsync($"/api/Category/Delete/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Delete_AsCustomer_ReturnsForbidden()
    {
        var customer = await _factory.CustomerClientAsync("cat-del-cust@test.com");
        var res = await customer.DeleteAsync($"/api/Category/Delete/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Delete_EmptyCategory_RemovesIt()
    {
        var admin = await _factory.AdminClientAsync();
        var created = await CreateAsync(admin, "To Delete");

        var res = await admin.DeleteAsync($"/api/Category/Delete/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/Category/Get/{created.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_UnknownId_ReturnsNotFound()
    {
        var admin = await _factory.AdminClientAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/Category/Delete/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Delete_CategoryWithMenuItems_ReturnsBadRequest_AndKeepsCategory()
    {
        var admin = await _factory.AdminClientAsync();
        var created = await CreateAsync(admin, "Has Items");

        // there is no MenuItem endpoint yet, so add one straight to the database
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApiContext>();
            db.MenuItems.Add(new MenuItem { Name = "Samosa", Price = 1.5m, CategoryId = created.Id });
            db.SaveChanges();
        }

        var res = await admin.DeleteAsync($"/api/Category/Delete/{created.Id}");

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/Category/Get/{created.Id}")).StatusCode);
    }
}
