using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using RMSWebApi.Data;
using RMSWebApi.Models;

namespace RMSWebApi.Tests;

public class MenuItemTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public MenuItemTests(ApiFactory factory) => _factory = factory;

    private static async Task<Category> CreateCategoryAsync(HttpClient admin, string name)
    {
        var res = await admin.PostAsJsonAsync("/api/Category/Create", new Category { Name = name });
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<Category>())!;
    }

    private static MenuItem NewItem(Guid categoryId, string name = "Pizza", decimal price = 9.5m, bool available = true) =>
        new() { Name = name, Price = price, Description = "Tasty", IsAvailable = available, CategoryId = categoryId };

    private static async Task<MenuItem> CreateItemAsync(HttpClient admin, MenuItem item)
    {
        var res = await admin.PostAsJsonAsync("/api/MenuItem/Create", item);
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<MenuItem>())!;
    }

    // ---------- Create ----------

    [Fact]
    public async Task Create_Anonymous_ReturnsUnauthorized()
    {
        var res = await _factory.CreateClient().PostAsJsonAsync("/api/MenuItem/Create", NewItem(Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Create_AsCustomer_ReturnsForbidden()
    {
        var customer = await _factory.CustomerClientAsync("menu-cust@test.com");
        var res = await customer.PostAsJsonAsync("/api/MenuItem/Create", NewItem(Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Create_AsAdmin_ReturnsItemWithGuidId()
    {
        var admin = await _factory.AdminClientAsync();
        var category = await CreateCategoryAsync(admin, "Pizzas");

        var item = await CreateItemAsync(admin, NewItem(category.Id, "Margherita", 8.25m));

        Assert.NotEqual(Guid.Empty, item.Id);
        Assert.Equal("Margherita", item.Name);
        Assert.Equal(8.25m, item.Price);
        Assert.Equal(category.Id, item.CategoryId);
    }

    [Fact]
    public async Task Create_IgnoresIdSentByClient()
    {
        var admin = await _factory.AdminClientAsync();
        var category = await CreateCategoryAsync(admin, "Own Id Cat");
        var sent = NewItem(category.Id, "Own Id");
        sent.Id = Guid.NewGuid();

        var created = await CreateItemAsync(admin, sent);

        Assert.NotEqual(sent.Id, created.Id);
    }

    [Fact]
    public async Task Create_UnknownCategory_ReturnsBadRequest()
    {
        var admin = await _factory.AdminClientAsync();
        var res = await admin.PostAsJsonAsync("/api/MenuItem/Create", NewItem(Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Create_NegativePrice_ReturnsBadRequest()
    {
        var admin = await _factory.AdminClientAsync();
        var category = await CreateCategoryAsync(admin, "Neg Price");
        var res = await admin.PostAsJsonAsync("/api/MenuItem/Create", NewItem(category.Id, "Bad", -1m));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Create_EmptyName_ReturnsBadRequest()
    {
        var admin = await _factory.AdminClientAsync();
        var category = await CreateCategoryAsync(admin, "Empty Name");
        var res = await admin.PostAsJsonAsync("/api/MenuItem/Create", NewItem(category.Id, ""));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    // ---------- GetAll (Admin/Staff) ----------

    [Fact]
    public async Task GetAll_Anonymous_ReturnsUnauthorized()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/MenuItem/GetAll")).StatusCode);
    }

    [Fact]
    public async Task GetAll_AsCustomer_ReturnsForbidden()
    {
        var customer = await _factory.CustomerClientAsync("menu-getall-cust@test.com");
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync("/api/MenuItem/GetAll")).StatusCode);
    }

    [Fact]
    public async Task GetAll_AsAdmin_IncludesUnavailableItemsAndCategory()
    {
        var admin = await _factory.AdminClientAsync();
        var category = await CreateCategoryAsync(admin, "All Cat");
        await CreateItemAsync(admin, NewItem(category.Id, "Hidden Dish", 5m, available: false));

        var list = await admin.GetFromJsonAsync<List<MenuItem>>("/api/MenuItem/GetAll");

        var hidden = list!.Single(m => m.Name == "Hidden Dish");
        Assert.False(hidden.IsAvailable);
        Assert.Equal("All Cat", hidden.Category!.Name);
    }

    [Fact]
    public async Task GetAll_AsStaff_ReturnsOk()
    {
        var admin = await _factory.AdminClientAsync();
        var branch = (await (await admin.PostAsJsonAsync("/api/Branch/Create", new Branch { Name = "Menu Branch" })).Content.ReadFromJsonAsync<Branch>())!;
        await admin.PostAsJsonAsync("/api/Staff/Create", new StaffRequest
        {
            FullName = "Menu Staff", Email = "menu-staff@test.com", Password = "secret123", BranchId = branch.Id
        });
        var staff = _factory.Authed(await _factory.LoginAsync("menu-staff@test.com", "secret123"));

        Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync("/api/MenuItem/GetAll")).StatusCode);
    }

    // ---------- GetAvailable (public) ----------

    [Fact]
    public async Task GetAvailable_Anonymous_ReturnsOnlyAvailableItems()
    {
        var admin = await _factory.AdminClientAsync();
        var category = await CreateCategoryAsync(admin, "Avail Cat");
        await CreateItemAsync(admin, NewItem(category.Id, "On The Menu", available: true));
        await CreateItemAsync(admin, NewItem(category.Id, "Sold Out", available: false));

        var res = await _factory.CreateClient().GetAsync("/api/MenuItem/GetAvailable");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var list = (await res.Content.ReadFromJsonAsync<List<MenuItem>>())!;
        Assert.Contains(list, m => m.Name == "On The Menu");
        Assert.DoesNotContain(list, m => m.Name == "Sold Out");
        Assert.All(list, m => Assert.True(m.IsAvailable));
    }

    [Fact]
    public async Task GetAvailable_FilteredByCategory_ReturnsOnlyThatCategory()
    {
        var admin = await _factory.AdminClientAsync();
        var drinks = await CreateCategoryAsync(admin, "Filter Drinks");
        var food = await CreateCategoryAsync(admin, "Filter Food");
        await CreateItemAsync(admin, NewItem(drinks.Id, "Filter Juice"));
        await CreateItemAsync(admin, NewItem(food.Id, "Filter Burger"));

        var list = await _factory.CreateClient().GetFromJsonAsync<List<MenuItem>>($"/api/MenuItem/GetAvailable?categoryId={drinks.Id}");

        Assert.Contains(list!, m => m.Name == "Filter Juice");
        Assert.DoesNotContain(list!, m => m.Name == "Filter Burger");
        Assert.All(list!, m => Assert.Equal(drinks.Id, m.CategoryId));
    }

    // ---------- Get ----------

    [Fact]
    public async Task Get_ExistingId_ReturnsItemWithCategory()
    {
        var admin = await _factory.AdminClientAsync();
        var category = await CreateCategoryAsync(admin, "Get Cat");
        var created = await CreateItemAsync(admin, NewItem(category.Id, "Get Me"));

        var res = await _factory.CreateClient().GetAsync($"/api/MenuItem/Get/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var item = (await res.Content.ReadFromJsonAsync<MenuItem>())!;
        Assert.Equal("Get Me", item.Name);
        Assert.Equal("Get Cat", item.Category!.Name);
    }

    [Fact]
    public async Task Get_UnknownId_ReturnsNotFound()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _factory.CreateClient().GetAsync($"/api/MenuItem/Get/{Guid.NewGuid()}")).StatusCode);
    }

    // ---------- Update ----------

    [Fact]
    public async Task Update_Anonymous_ReturnsUnauthorized()
    {
        var res = await _factory.CreateClient().PutAsJsonAsync("/api/MenuItem/Update", NewItem(Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Update_AsCustomer_ReturnsForbidden()
    {
        var customer = await _factory.CustomerClientAsync("menu-upd-cust@test.com");
        var res = await customer.PutAsJsonAsync("/api/MenuItem/Update", NewItem(Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Update_AsAdmin_ChangesAllFields()
    {
        var admin = await _factory.AdminClientAsync();
        var first = await CreateCategoryAsync(admin, "Upd First");
        var second = await CreateCategoryAsync(admin, "Upd Second");
        var created = await CreateItemAsync(admin, NewItem(first.Id, "Before", 5m));
        created.Name = "After";
        created.Price = 7.75m;
        created.Description = "New description";
        created.IsAvailable = false;
        created.CategoryId = second.Id;
        created.Category = null;

        var res = await admin.PutAsJsonAsync("/api/MenuItem/Update", created);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var fetched = (await _factory.CreateClient().GetFromJsonAsync<MenuItem>($"/api/MenuItem/Get/{created.Id}"))!;
        Assert.Equal("After", fetched.Name);
        Assert.Equal(7.75m, fetched.Price);
        Assert.Equal("New description", fetched.Description);
        Assert.False(fetched.IsAvailable);
        Assert.Equal(second.Id, fetched.CategoryId);
    }

    [Fact]
    public async Task Update_UnknownId_ReturnsNotFound()
    {
        var admin = await _factory.AdminClientAsync();
        var category = await CreateCategoryAsync(admin, "Upd Unknown");
        var item = NewItem(category.Id);
        item.Id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync("/api/MenuItem/Update", item)).StatusCode);
    }

    [Fact]
    public async Task Update_UnknownCategory_ReturnsBadRequest_AndKeepsItem()
    {
        var admin = await _factory.AdminClientAsync();
        var category = await CreateCategoryAsync(admin, "Upd Bad Cat");
        var created = await CreateItemAsync(admin, NewItem(category.Id, "Stays"));
        created.CategoryId = Guid.NewGuid();
        created.Category = null;

        var res = await admin.PutAsJsonAsync("/api/MenuItem/Update", created);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var fetched = (await admin.GetFromJsonAsync<MenuItem>($"/api/MenuItem/Get/{created.Id}"))!;
        Assert.Equal(category.Id, fetched.CategoryId);
    }

    [Fact]
    public async Task Update_NegativePrice_ReturnsBadRequest()
    {
        var admin = await _factory.AdminClientAsync();
        var category = await CreateCategoryAsync(admin, "Upd Neg");
        var created = await CreateItemAsync(admin, NewItem(category.Id, "Priced", 5m));
        created.Price = -3m;
        created.Category = null;

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/MenuItem/Update", created)).StatusCode);
        Assert.Equal(5m, (await admin.GetFromJsonAsync<MenuItem>($"/api/MenuItem/Get/{created.Id}"))!.Price);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task Delete_Anonymous_ReturnsUnauthorized()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().DeleteAsync($"/api/MenuItem/Delete/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Delete_AsCustomer_ReturnsForbidden()
    {
        var customer = await _factory.CustomerClientAsync("menu-del-cust@test.com");
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.DeleteAsync($"/api/MenuItem/Delete/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Delete_ItemNotInOrders_RemovesIt()
    {
        var admin = await _factory.AdminClientAsync();
        var category = await CreateCategoryAsync(admin, "Del Cat");
        var created = await CreateItemAsync(admin, NewItem(category.Id, "Delete Me"));

        var res = await admin.DeleteAsync($"/api/MenuItem/Delete/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/MenuItem/Get/{created.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_UnknownId_ReturnsNotFound()
    {
        var admin = await _factory.AdminClientAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/MenuItem/Delete/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Delete_ItemInPastOrders_ReturnsBadRequest_AndKeepsItem()
    {
        var admin = await _factory.AdminClientAsync();
        var category = await CreateCategoryAsync(admin, "Ordered Cat");
        var created = await CreateItemAsync(admin, NewItem(category.Id, "Ordered Dish"));

        // there is no Order endpoint yet, so put a past order straight into the database
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApiContext>();
            var order = new Order { CustomerId = Guid.NewGuid(), BranchId = Guid.NewGuid(), Status = "Completed", TotalAmount = 9.5m };
            order.Items.Add(new OrderItem { MenuItemId = created.Id, Quantity = 1, UnitPrice = 9.5m });
            db.Orders.Add(order);
            db.SaveChanges();
        }

        var res = await admin.DeleteAsync($"/api/MenuItem/Delete/{created.Id}");

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/MenuItem/Get/{created.Id}")).StatusCode);
    }
}
