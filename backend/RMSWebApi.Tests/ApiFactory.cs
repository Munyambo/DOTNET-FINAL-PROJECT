using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RMSWebApi.Data;
using RMSWebApi.Models;
using Microsoft.AspNetCore.Identity;

namespace RMSWebApi.Tests;

// Starts the real API in memory. PostgreSQL is replaced by an in-memory
// database so the tests need no Docker and every test class starts clean.
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = Guid.NewGuid().ToString();
    private int _ipCounter;

    public const string AdminEmail = "admin@test.com";
    public const string AdminPassword = "admin123";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {

        // normal tests make many requests as the same user, so the limits are raised here
        // (RateLimitTests uses low limits to prove the 429)
        builder.UseSetting("RateLimits:GlobalPerMinute", "100000");
        builder.UseSetting("RateLimits:OrdersPerMinute", "100000");

        builder.ConfigureServices(services =>
        {
            // remove the Npgsql registration of ApiContext
            var toRemove = services.Where(d =>
                d.ServiceType == typeof(DbContextOptions<ApiContext>) ||
                (d.ServiceType.IsGenericType &&
                 d.ServiceType.GetGenericArguments().Contains(typeof(ApiContext)))).ToList();
            foreach (var d in toRemove) services.Remove(d);

            services.AddDbContext<ApiContext>(o => o.UseInMemoryDatabase(_dbName));

            // The login/register rate limit counts per IP and TestServer has no IP,
            // so give every request its own fake IP. (The limit has its own test.)
            services.AddSingleton<IStartupFilter>(new FakeIpStartupFilter(this));
        });
    }

    private class FakeIpStartupFilter(ApiFactory factory) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (ctx, nextMiddleware) =>
            {
                if (ctx.Request.Headers.TryGetValue("X-Test-Ip", out var ip))
                    ctx.Connection.RemoteIpAddress = System.Net.IPAddress.Parse(ip.ToString());
                else
                {
                    var n = Interlocked.Increment(ref factory._ipCounter);
                    ctx.Connection.RemoteIpAddress = new System.Net.IPAddress([10, 0, (byte)(n / 256 % 256), (byte)(n % 256)]);
                }
                await nextMiddleware();
            });
            next(app);
        };
    }

    // put an Admin straight into the database (there is no endpoint to create one)
    public void SeedAdmin()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiContext>();
        if (db.UsersR.Any(u => u.Email == AdminEmail)) return;
        var admin = new UsersR { Email = AdminEmail, Role = "Admin" };
        admin.PasswordHash = new PasswordHasher<UsersR>().HashPassword(admin, AdminPassword);
        db.UsersR.Add(admin);
        db.SaveChanges();
    }

    // give a branch some portions of a dish, straight in the test database
    public void SetStock(Guid branchId, Guid menuItemId, int quantity)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApiContext>();
        var stock = db.BranchStocks.FirstOrDefault(s => s.BranchId == branchId && s.MenuItemId == menuItemId);
        if (stock == null)
        {
            stock = new BranchStock { BranchId = branchId, MenuItemId = menuItemId };
            db.BranchStocks.Add(stock);
        }
        stock.Quantity = quantity;
        db.SaveChanges();
    }
    public async Task<string> LoginAsync(string email, string password)
    {
        var client = CreateClient();
        var res = await client.PostAsJsonAsync("/api/Auth/Login", new LoginRequest { Email = email, Password = password });
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<LoginResult>();
        return body!.Token!;
    }

    public async Task<HttpClient> AdminClientAsync()
    {
        SeedAdmin();
        return Authed(await LoginAsync(AdminEmail, AdminPassword));
    }

    // registers a new customer and returns a client logged in as them
    public async Task<HttpClient> CustomerClientAsync(string email = "customer@test.com", string password = "secret123")
    {
        var client = CreateClient();
        var reg = await client.PostAsJsonAsync("/api/Auth/Register",
            new RegisterRequest { FullName = "Test Customer", Email = email, Password = password, Phone = "0780000000", Address = "Kigali" });
        reg.EnsureSuccessStatusCode();
        return Authed(await LoginAsync(email, password));
    }

    public HttpClient Authed(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public record LoginResult(string? Token, string? Role, string? Name, Guid UserId, bool MfaRequired);
}
