using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using RMSWebApi.Data;
using RMSWebApi.Models;

namespace RMSWebApi.Tests;

public class PasswordStorageTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public PasswordStorageTests(ApiFactory factory) => _factory = factory;

    private string StoredHash(string email)
    {
        using var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<ApiContext>().UsersR.Single(u => u.Email == email).PasswordHash;
    }

    [Fact]
    public async Task Register_SamePasswordForTwoUsers_GivesDifferentStoredHashes()
    {
        await _factory.CustomerClientAsync("salt-a@test.com", "secret123");
        await _factory.CustomerClientAsync("salt-b@test.com", "secret123");

        var a = StoredHash("salt-a@test.com");
        var b = StoredHash("salt-b@test.com");

        Assert.NotEqual(a, b);                 // different random salts
        Assert.DoesNotContain("secret123", a); // never the plain password
    }

    [Fact]
    public async Task StaffCreate_StoresHashThatIdentityCanVerify()
    {
        var admin = await _factory.AdminClientAsync();
        var branch = (await (await admin.PostAsJsonAsync("/api/Branch/Create", new Branch { Name = "Hash Branch" })).Content.ReadFromJsonAsync<Branch>())!;
        await admin.PostAsJsonAsync("/api/Staff/Create", new StaffRequest
        {
            FullName = "Hash Staff", Email = "hash-staff@test.com", Password = "secret123", BranchId = branch.Id
        });

        var hasher = new PasswordHasher<UsersR>();
        var user = new UsersR();
        Assert.NotEqual(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, StoredHash("hash-staff@test.com"), "secret123"));
        Assert.Equal(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, StoredHash("hash-staff@test.com"), "wrong"));
    }

    [Fact]
    public async Task Login_WithHashStoredByIdentity_Works()
    {
        await _factory.CustomerClientAsync("identity-login@test.com", "secret123");
        var res = await _factory.CreateClient().PostAsJsonAsync("/api/Auth/Login", new LoginRequest { Email = "identity-login@test.com", Password = "secret123" });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }
}
