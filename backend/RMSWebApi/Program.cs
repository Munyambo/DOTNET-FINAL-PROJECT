using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RMSWebApi.Data;
using RMSWebApi.Models;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.OpenApi;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddScoped<IPasswordHasher<UsersR>, PasswordHasher<UsersR>>();

// A hosting platform sets DATABASE_URL; on our own machines appsettings.json is used
var databaseUrl = builder.Configuration["DATABASE_URL"];
var connectionString = string.IsNullOrEmpty(databaseUrl)
    ? builder.Configuration.GetConnectionString("DefaultConnection")
    : DatabaseUrl.ToConnectionString(databaseUrl);
builder.Services.AddDbContext<ApiContext>(options => options.UseNpgsql(connectionString));

// Controllers ( our API Endpoints)
// Numbers are only numbers (fixes "integer | string" in Swagger)
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict);

// memory cache: keeps often-read data (menu, categories, branches) inside the API for a short time
builder.Services.AddMemoryCache();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);
// 3. OpenAPI description of the API (used by the Swagger page)
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        };
        document.Security ??= new List<OpenApiSecurityRequirement>();
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
        });
        return Task.CompletedTask;
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactApp", policy =>
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// Behind a hosting platform's proxy every request seems to come from the proxy,
// so the platform's header with the visitor's IP is used when one is configured
var clientIpHeader = builder.Configuration["ClientIpHeader"];

// rate limiting
// Rate limit numbers come from appsettings.json ("RateLimits")
var limits = builder.Configuration.GetSection("RateLimits");
int globalPerMinute = limits.GetValue("GlobalPerMinute", 50);
int loginPerMinute = limits.GetValue("LoginPerMinute", 5);
int ordersPerMinute = limits.GetValue("OrdersPerMinute", 10);

// The visitor's IP (behind Render we read the real IP from a header)
string ClientIp(HttpContext ctx) =>
    (string.IsNullOrEmpty(clientIpHeader) ? null : ctx.Request.Headers[clientIpHeader].FirstOrDefault())
    ?? ctx.Connection.RemoteIpAddress?.ToString()
    ?? "unknown";

// Logged in: count per user (from the token). Not logged in: count per IP.
string ClientKey(HttpContext ctx)
{
    var userId = ctx.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    return userId != null ? "user:" + userId : "ip:" + ClientIp(ctx);
}

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // A clear message + "Retry-After" (how many seconds to wait)
    options.OnRejected = async (context, token) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
        await context.HttpContext.Response.WriteAsync("Too many requests. Please wait a moment and try again.", token);
    };

    // GLOBAL: every endpoint, 50 requests per minute per user (or per IP)
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(ClientKey(ctx), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = globalPerMinute,
            Window = TimeSpan.FromMinutes(1)
        }));

    // LOGIN / REGISTER: 5 per minute per IP (stops password guessing)
    options.AddPolicy("login", ctx =>
        RateLimitPartition.GetFixedWindowLimiter(ClientIp(ctx), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = loginPerMinute,
            Window = TimeSpan.FromMinutes(1)
        }));

    // ORDERS: 10 checkouts per minute per user (stops order spam)
    options.AddPolicy("orders", ctx =>
        RateLimitPartition.GetFixedWindowLimiter(ClientKey(ctx), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = ordersPerMinute,
            Window = TimeSpan.FromMinutes(1)
        }));
});

// guard who checks the stamp on the wristband (JWT) to see if it is valid and not expired
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
    });

var app = builder.Build();

// Command line helper: dotnet run --project RMSWebApi -- create-admin <email> <password>
// There is no endpoint that creates an Admin, so this is how the first one is made.
if (args.Length > 0 && args[0] == "create-admin")
{
    if (args.Length != 3 || args[2].Length < 6)
    {
        Console.WriteLine("Usage: dotnet run --project RMSWebApi -- create-admin <email> <password (min 6 characters)>");
        return 1;
    }

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApiContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<UsersR>>();

    if (db.UsersR.Any(u => u.Email == args[1]))
    {
        Console.WriteLine($"A user with the email {args[1]} already exists. Nothing was changed.");
        return 1;
    }

    var admin = new UsersR { Email = args[1], Role = "Admin", IsActive = true };
    admin.PasswordHash = hasher.HashPassword(admin, args[2]);
    db.UsersR.Add(admin);
    db.SaveChanges();
    Console.WriteLine($"Admin {args[1]} created. You can now log in.");
    return 0;
}

// Command line helper: dotnet run --project RMSWebApi -- reset-mfa <email>
// For a locked-out user, including an admin who lost their phone.
if (args.Length > 0 && args[0] == "reset-mfa")
{
    if (args.Length != 2)
    {
        Console.WriteLine("Usage: dotnet run --project RMSWebApi -- reset-mfa <email>");
        return 1;
    }

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApiContext>();
    var user = db.UsersR.FirstOrDefault(u => u.Email == args[1]);
    if (user == null)
    {
        Console.WriteLine($"No user with the email {args[1]}. Nothing was changed.");
        return 1;
    }

    user.TurnOffMfa();
    db.SaveChanges();
    Console.WriteLine($"MFA is now off for {args[1]}.");
    return 0;
}

// On the server, create or update the tables when the app starts
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<ApiContext>().Database.Migrate();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "RMS API"));
}

// Serve the built React site from wwwroot (it only exists in the Docker image)
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors("ReactApp");

app.UseAuthentication();

app.UseRateLimiter();

app.UseAuthorization();

app.MapControllers();

// An unknown API address is a 404; any other address is a React page
app.MapFallback("api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();
return 0;

// lets the test project start the API with WebApplicationFactory<Program>
public partial class Program { }
