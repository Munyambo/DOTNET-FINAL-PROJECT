using System.Net;
using System.Net.Http.Json;
using RMSWebApi.Models;

namespace RMSWebApi.Tests;

public class StaffTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public StaffTests(ApiFactory factory) => _factory = factory;

    private async Task<Branch> CreateBranchAsync(HttpClient admin, string name = "Staff Branch") =>
        (await (await admin.PostAsJsonAsync("/api/Branch/Create", new Branch { Name = name })).Content.ReadFromJsonAsync<Branch>())!;

    private static StaffRequest NewStaff(Guid branchId, string email) =>
        new() { FullName = "Alice Waiter", Email = email, Password = "secret123", Position = "Waiter", Phone = "0782222222", BranchId = branchId };

    [Fact]
    public async Task AllEndpoints_Anonymous_ReturnUnauthorized()
    {
        var client = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/Staff/GetAll")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/api/Staff/Get/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync($"/api/Staff/Delete/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task GetAll_AsCustomer_ReturnsForbidden()
    {
        var customer = await _factory.CustomerClientAsync("staff-cust@test.com");
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync("/api/Staff/GetAll")).StatusCode);
    }

    [Fact]
    public async Task Create_AsAdmin_CreatesStaffAndLogin()
    {
        var admin = await _factory.AdminClientAsync();
        var branch = await CreateBranchAsync(admin);

        var res = await admin.PostAsJsonAsync("/api/Staff/Create", NewStaff(branch.Id, "alice@test.com"));

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var staff = await res.Content.ReadFromJsonAsync<Staff>();
        Assert.NotEqual(Guid.Empty, staff!.Id);
        Assert.NotNull(staff.UserId);
        Assert.Equal(branch.Id, staff.BranchId);

        // the new staff member can log in with the role Staff
        var login = await _factory.CreateClient().PostAsJsonAsync("/api/Auth/Login", new LoginRequest { Email = "alice@test.com", Password = "secret123" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal("Staff", (await login.Content.ReadFromJsonAsync<ApiFactory.LoginResult>())!.Role);
    }

    [Fact]
    public async Task Create_DuplicateEmail_ReturnsBadRequest()
    {
        var admin = await _factory.AdminClientAsync();
        var branch = await CreateBranchAsync(admin);
        await admin.PostAsJsonAsync("/api/Staff/Create", NewStaff(branch.Id, "dup-staff@test.com"));

        var res = await admin.PostAsJsonAsync("/api/Staff/Create", NewStaff(branch.Id, "dup-staff@test.com"));

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task GetAll_And_Get_ReturnStaffWithBranch()
    {
        var admin = await _factory.AdminClientAsync();
        var branch = await CreateBranchAsync(admin, "Branch For Get");
        var staff = (await (await admin.PostAsJsonAsync("/api/Staff/Create", NewStaff(branch.Id, "get-staff@test.com"))).Content.ReadFromJsonAsync<Staff>())!;

        var all = await admin.GetFromJsonAsync<List<Staff>>("/api/Staff/GetAll");
        Assert.Contains(all!, s => s.Id == staff.Id);

        var one = await admin.GetFromJsonAsync<Staff>($"/api/Staff/Get/{staff.Id}");
        Assert.Equal("Branch For Get", one!.Branch!.Name);
    }

    [Fact]
    public async Task Get_UnknownId_ReturnsNotFound()
    {
        var admin = await _factory.AdminClientAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/Staff/Get/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Update_AsAdmin_ChangesStaff()
    {
        var admin = await _factory.AdminClientAsync();
        var branch = await CreateBranchAsync(admin);
        var staff = (await (await admin.PostAsJsonAsync("/api/Staff/Create", NewStaff(branch.Id, "upd-staff@test.com"))).Content.ReadFromJsonAsync<Staff>())!;
        staff.Position = "Chef";
        staff.Branch = null;

        var res = await admin.PutAsJsonAsync("/api/Staff/Update", staff);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var fetched = await admin.GetFromJsonAsync<Staff>($"/api/Staff/Get/{staff.Id}");
        Assert.Equal("Chef", fetched!.Position);
    }

    [Fact]
    public async Task Delete_AsAdmin_RemovesStaffAndLogin()
    {
        var admin = await _factory.AdminClientAsync();
        var branch = await CreateBranchAsync(admin);
        var staff = (await (await admin.PostAsJsonAsync("/api/Staff/Create", NewStaff(branch.Id, "del-staff@test.com"))).Content.ReadFromJsonAsync<Staff>())!;

        var res = await admin.DeleteAsync($"/api/Staff/Delete/{staff.Id}");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/Staff/Get/{staff.Id}")).StatusCode);
        var login = await _factory.CreateClient().PostAsJsonAsync("/api/Auth/Login", new LoginRequest { Email = "del-staff@test.com", Password = "secret123" });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Delete_UnknownId_ReturnsNotFound()
    {
        var admin = await _factory.AdminClientAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/Staff/Delete/{Guid.NewGuid()}")).StatusCode);
    }
}
