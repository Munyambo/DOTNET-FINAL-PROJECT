using System.Net;
using System.Net.Http.Json;
using RMSWebApi.Models;

namespace RMSWebApi.Tests;

public class BranchTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public BranchTests(ApiFactory factory) => _factory = factory;

    private static BranchRequest NewBranch(string name = "Kigali Central") =>
        new() { Name = name, Address = "KN 4 Ave", Phone = "0781111111" };

    [Fact]
    public async Task GetAll_Anonymous_ReturnsOk()
    {
        var res = await _factory.CreateClient().GetAsync("/api/Branch/GetAll");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Create_Anonymous_ReturnsUnauthorized()
    {
        var res = await _factory.CreateClient().PostAsJsonAsync("/api/Branch/Create", NewBranch());
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Create_AsCustomer_ReturnsForbidden()
    {
        var customer = await _factory.CustomerClientAsync("branch-cust@test.com");
        var res = await customer.PostAsJsonAsync("/api/Branch/Create", NewBranch());
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Create_AsAdmin_ReturnsBranchWithGuidId()
    {
        var admin = await _factory.AdminClientAsync();
        var res = await admin.PostAsJsonAsync("/api/Branch/Create", NewBranch());
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var branch = await res.Content.ReadFromJsonAsync<Branch>();
        Assert.NotEqual(Guid.Empty, branch!.Id);
        Assert.Equal("Kigali Central", branch.Name);
    }

    [Fact]
    public async Task Create_IgnoresIdSentByClient()
    {
        var admin = await _factory.AdminClientAsync();
        var sentId = Guid.NewGuid();
        // A client that still sends an "id" must not be able to choose it
        var body = new { id = sentId, name = "Own Id", address = "KN 4 Ave", phone = "0781111111" };
        var branch = await (await admin.PostAsJsonAsync("/api/Branch/Create", body)).Content.ReadFromJsonAsync<Branch>();
        Assert.NotEqual(sentId, branch!.Id);
        Assert.NotEqual(Guid.Empty, branch.Id);
    }

    [Fact]
    public async Task Create_WithoutName_ReturnsBadRequest()
    {
        var admin = await _factory.AdminClientAsync();
        var res = await admin.PostAsJsonAsync("/api/Branch/Create", new { address = "KN 4 Ave" });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Get_ExistingId_ReturnsBranch()
    {
        var admin = await _factory.AdminClientAsync();
        var created = await (await admin.PostAsJsonAsync("/api/Branch/Create", NewBranch("Get One"))).Content.ReadFromJsonAsync<Branch>();

        var res = await _factory.CreateClient().GetAsync($"/api/Branch/Get/{created!.Id}");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("Get One", (await res.Content.ReadFromJsonAsync<Branch>())!.Name);
    }

    [Fact]
    public async Task Get_UnknownId_ReturnsNotFound()
    {
        var res = await _factory.CreateClient().GetAsync($"/api/Branch/Get/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task Get_IntegerId_ReturnsNotFound()
    {
        // ids are Guids now, an old integer id matches no route
        var res = await _factory.CreateClient().GetAsync("/api/Branch/Get/1");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task GetAll_ListsCreatedBranch()
    {
        var admin = await _factory.AdminClientAsync();
        await admin.PostAsJsonAsync("/api/Branch/Create", NewBranch("Listed Branch"));
        var list = await _factory.CreateClient().GetFromJsonAsync<List<Branch>>("/api/Branch/GetAll");
        Assert.Contains(list!, b => b.Name == "Listed Branch");
    }

    [Fact]
    public async Task Update_AsAdmin_ChangesBranch()
    {
        var admin = await _factory.AdminClientAsync();
        var created = (await (await admin.PostAsJsonAsync("/api/Branch/Create", NewBranch("Before"))).Content.ReadFromJsonAsync<Branch>())!;
        created.Name = "After";

        var res = await admin.PutAsJsonAsync("/api/Branch/Update", created);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var fetched = await _factory.CreateClient().GetFromJsonAsync<Branch>($"/api/Branch/Get/{created.Id}");
        Assert.Equal("After", fetched!.Name);
    }

    [Fact]
    public async Task Update_AsCustomer_ReturnsForbidden()
    {
        var customer = await _factory.CustomerClientAsync("branch-upd@test.com");
        var res = await customer.PutAsJsonAsync("/api/Branch/Update", new Branch { Id = Guid.NewGuid(), Name = "x" });
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Delete_AsAdmin_RemovesBranch()
    {
        var admin = await _factory.AdminClientAsync();
        var created = (await (await admin.PostAsJsonAsync("/api/Branch/Create", NewBranch("To Delete"))).Content.ReadFromJsonAsync<Branch>())!;

        var res = await admin.DeleteAsync($"/api/Branch/Delete/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var after = await _factory.CreateClient().GetAsync($"/api/Branch/Get/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, after.StatusCode);
    }

    [Fact]
    public async Task Delete_UnknownId_ReturnsNotFound()
    {
        var admin = await _factory.AdminClientAsync();
        var res = await admin.DeleteAsync($"/api/Branch/Delete/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task Delete_BranchWithStaff_ReturnsBadRequest()
    {
        var admin = await _factory.AdminClientAsync();
        var branch = (await (await admin.PostAsJsonAsync("/api/Branch/Create", NewBranch("Has Staff"))).Content.ReadFromJsonAsync<Branch>())!;
        await admin.PostAsJsonAsync("/api/Staff/Create", new StaffRequest
        {
            FullName = "Waiter One", Email = "waiter-branch@test.com", Password = "secret123", BranchId = branch.Id
        });

        var res = await admin.DeleteAsync($"/api/Branch/Delete/{branch.Id}");

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }
}
