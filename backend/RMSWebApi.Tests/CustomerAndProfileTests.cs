using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RMSWebApi.Models;

namespace RMSWebApi.Tests;

public class CustomerAndProfileTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public CustomerAndProfileTests(ApiFactory factory) => _factory = factory;

    private static async Task<JsonElement> FindCustomerAsync(HttpClient admin, string email)
    {
        var list = await admin.GetFromJsonAsync<JsonElement>("/api/Customer/GetAll");
        return list.EnumerateArray().First(c => c.GetProperty("email").GetString() == email);
    }

    // ---------- Customer (admin only) ----------

    [Fact]
    public async Task Customer_Endpoints_AsCustomer_ReturnForbidden()
    {
        var customer = await _factory.CustomerClientAsync("cust-forbidden@test.com");
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync("/api/Customer/GetAll")).StatusCode);
    }

    [Fact]
    public async Task Customer_GetAll_Anonymous_ReturnsUnauthorized()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/Customer/GetAll")).StatusCode);
    }

    [Fact]
    public async Task Customer_GetAll_ReturnsRegisteredCustomerWithEmail()
    {
        await _factory.CustomerClientAsync("listed-cust@test.com");
        var admin = await _factory.AdminClientAsync();

        var c = await FindCustomerAsync(admin, "listed-cust@test.com");

        Assert.Equal("Test Customer", c.GetProperty("fullName").GetString());
        Assert.True(c.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Customer_GetAll_SearchFiltersByName()
    {
        await _factory.CustomerClientAsync("search-cust@test.com");
        var admin = await _factory.AdminClientAsync();

        var hit = await admin.GetFromJsonAsync<JsonElement>("/api/Customer/GetAll?search=Test");
        var miss = await admin.GetFromJsonAsync<JsonElement>("/api/Customer/GetAll?search=zzzzzz");

        Assert.True(hit.GetArrayLength() > 0);
        Assert.Equal(0, miss.GetArrayLength());
    }

    [Fact]
    public async Task Customer_Get_ExistingAndUnknown()
    {
        await _factory.CustomerClientAsync("get-cust@test.com");
        var admin = await _factory.AdminClientAsync();
        var id = (await FindCustomerAsync(admin, "get-cust@test.com")).GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/Customer/Get/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/Customer/Get/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Customer_Update_AsAdmin_ChangesCustomer()
    {
        await _factory.CustomerClientAsync("upd-cust@test.com");
        var admin = await _factory.AdminClientAsync();
        var id = (await FindCustomerAsync(admin, "upd-cust@test.com")).GetProperty("id").GetGuid();
        var customer = (await admin.GetFromJsonAsync<Customer>($"/api/Customer/Get/{id}"))!;
        customer.FullName = "Renamed By Admin";

        var res = await admin.PutAsJsonAsync("/api/Customer/Update", customer);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("Renamed By Admin", (await admin.GetFromJsonAsync<Customer>($"/api/Customer/Get/{id}"))!.FullName);
    }

    [Fact]
    public async Task Customer_ToggleActive_DeactivatesThenBlocksLoginThenReactivates()
    {
        await _factory.CustomerClientAsync("toggle-cust@test.com", "secret123");
        var admin = await _factory.AdminClientAsync();
        var id = (await FindCustomerAsync(admin, "toggle-cust@test.com")).GetProperty("id").GetGuid();
        var login = new LoginRequest { Email = "toggle-cust@test.com", Password = "secret123" };

        // deactivate
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsync($"/api/Customer/ToggleActive/{id}", null)).StatusCode);
        Assert.False((await FindCustomerAsync(admin, "toggle-cust@test.com")).GetProperty("isActive").GetBoolean());
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().PostAsJsonAsync("/api/Auth/Login", login)).StatusCode);

        // activate again
        await admin.PutAsync($"/api/Customer/ToggleActive/{id}", null);
        Assert.Equal(HttpStatusCode.OK, (await _factory.CreateClient().PostAsJsonAsync("/api/Auth/Login", login)).StatusCode);
    }

    [Fact]
    public async Task Customer_ToggleActive_UnknownId_ReturnsNotFound()
    {
        var admin = await _factory.AdminClientAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsync($"/api/Customer/ToggleActive/{Guid.NewGuid()}", null)).StatusCode);
    }

    // ---------- Profile (customer only) ----------

    [Fact]
    public async Task Profile_GetMine_Anonymous_ReturnsUnauthorized()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/Profile/GetMine")).StatusCode);
    }

    [Fact]
    public async Task Profile_GetMine_AsAdmin_ReturnsForbidden()
    {
        var admin = await _factory.AdminClientAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/Profile/GetMine")).StatusCode);
    }

    [Fact]
    public async Task Profile_GetMine_ReturnsOwnDetails()
    {
        var customer = await _factory.CustomerClientAsync("profile-get@test.com");

        var res = await customer.GetAsync("/api/Profile/GetMine");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var json = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Test Customer", json.GetProperty("fullName").GetString());
        Assert.Equal("profile-get@test.com", json.GetProperty("email").GetString());
        Assert.Equal("Kigali", json.GetProperty("address").GetString());
    }

    [Fact]
    public async Task Profile_UpdateMine_ChangesOnlyOwnProfile()
    {
        var me = await _factory.CustomerClientAsync("profile-me@test.com");
        var other = await _factory.CustomerClientAsync("profile-other@test.com");

        var res = await me.PutAsJsonAsync("/api/Profile/UpdateMine", new ProfileRequest { FullName = "New Name", Phone = "0799999999", Address = "Huye" });

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var mine = await me.GetFromJsonAsync<JsonElement>("/api/Profile/GetMine");
        Assert.Equal("New Name", mine.GetProperty("fullName").GetString());
        Assert.Equal("Huye", mine.GetProperty("address").GetString());

        var theirs = await other.GetFromJsonAsync<JsonElement>("/api/Profile/GetMine");
        Assert.Equal("Test Customer", theirs.GetProperty("fullName").GetString());
    }
}
