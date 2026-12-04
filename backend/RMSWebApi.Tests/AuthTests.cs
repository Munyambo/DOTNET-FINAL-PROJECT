using System.Net;
using System.Net.Http.Json;
using OtpNet;
using RMSWebApi.Models;

namespace RMSWebApi.Tests;

public class AuthTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public AuthTests(ApiFactory factory) => _factory = factory;

    private static RegisterRequest NewUser(string email, string password = "secret123") =>
        new() { FullName = "Jane Doe", Email = email, Password = password, Phone = "0781234567", Address = "Kigali" };

    [Fact]
    public async Task Register_NewEmail_ReturnsOk()
    {
        var res = await _factory.CreateClient().PostAsJsonAsync("/api/Auth/Register", NewUser("register-ok@test.com"));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsBadRequest()
    {
        var client = _factory.CreateClient();
        await client.PostAsJsonAsync("/api/Auth/Register", NewUser("dup@test.com"));
        var res = await client.PostAsJsonAsync("/api/Auth/Register", NewUser("dup@test.com"));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Register_ShortPassword_ReturnsBadRequest()
    {
        var res = await _factory.CreateClient().PostAsJsonAsync("/api/Auth/Register", NewUser("short@test.com", "123"));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Login_CorrectCredentials_ReturnsTokenAndCustomerRole()
    {
        var client = _factory.CreateClient();
        await client.PostAsJsonAsync("/api/Auth/Register", NewUser("login-ok@test.com"));

        var res = await client.PostAsJsonAsync("/api/Auth/Login", new LoginRequest { Email = "login-ok@test.com", Password = "secret123" });

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<ApiFactory.LoginResult>();
        Assert.False(string.IsNullOrEmpty(body!.Token));
        Assert.Equal("Customer", body.Role);
        Assert.NotEqual(Guid.Empty, body.UserId);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();
        await client.PostAsJsonAsync("/api/Auth/Register", NewUser("wrongpw@test.com"));
        var res = await client.PostAsJsonAsync("/api/Auth/Login", new LoginRequest { Email = "wrongpw@test.com", Password = "nope-nope" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Login_UnknownEmail_ReturnsUnauthorized()
    {
        var res = await _factory.CreateClient().PostAsJsonAsync("/api/Auth/Login", new LoginRequest { Email = "ghost@test.com", Password = "secret123" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Me_WithoutToken_ReturnsUnauthorized()
    {
        var res = await _factory.CreateClient().GetAsync("/api/Auth/Me");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Me_WithToken_ReturnsEmailAndRole()
    {
        var client = await _factory.CustomerClientAsync("me@test.com");
        var res = await client.GetAsync("/api/Auth/Me");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var text = await res.Content.ReadAsStringAsync();
        Assert.Contains("me@test.com", text);
        Assert.Contains("Customer", text);
    }

    [Fact]
    public async Task Login_SixthAttemptFromSameIp_IsRateLimited()
    {
        var client = _factory.CreateClient();
        HttpStatusCode last = default;
        for (int i = 0; i < 6; i++)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, "/api/Auth/Login")
            {
                Content = JsonContent.Create(new LoginRequest { Email = "x@test.com", Password = "whatever" })
            };
            req.Headers.Add("X-Test-Ip", "203.0.113.7");
            last = (await client.SendAsync(req)).StatusCode;
        }
        Assert.Equal(HttpStatusCode.TooManyRequests, last);
    }

    [Fact]
    public async Task Mfa_FullFlow_LoginNeedsCodeAfterEnabling()
    {
        var email = "mfa@test.com";
        var client = await _factory.CustomerClientAsync(email);

        // 1. get a secret
        var setup = await client.PostAsync("/api/Auth/SetupMfa", null);
        Assert.Equal(HttpStatusCode.OK, setup.StatusCode);
        var secret = (await setup.Content.ReadFromJsonAsync<SetupResult>())!.Secret;

        // 2. a wrong code must not enable it
        var bad = await client.PostAsJsonAsync("/api/Auth/EnableMfa", new MfaCodeRequest { Code = "000000" });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        // 3. a correct code enables it
        string Code() => new Totp(Base32Encoding.ToBytes(secret)).ComputeTotp();
        var ok = await client.PostAsJsonAsync("/api/Auth/EnableMfa", new MfaCodeRequest { Code = Code() });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);

        // 4. the QR code image is available
        var qr = await client.GetAsync("/api/Auth/MfaQrCode");
        Assert.Equal(HttpStatusCode.OK, qr.StatusCode);
        Assert.Equal("image/png", qr.Content.Headers.ContentType!.MediaType);

        // 5. login without a code asks for one
        var anon = _factory.CreateClient();
        var noCode = await anon.PostAsJsonAsync("/api/Auth/Login", new LoginRequest { Email = email, Password = "secret123" });
        Assert.True((await noCode.Content.ReadFromJsonAsync<ApiFactory.LoginResult>())!.MfaRequired);

        // 6. wrong code is refused, right code gives a token
        var wrong = await anon.PostAsJsonAsync("/api/Auth/LoginMfa", new MfaLoginRequest { Email = email, Password = "secret123", Code = "000000" });
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        var good = await anon.PostAsJsonAsync("/api/Auth/LoginMfa", new MfaLoginRequest { Email = email, Password = "secret123", Code = Code() });
        Assert.Equal(HttpStatusCode.OK, good.StatusCode);
        Assert.False(string.IsNullOrEmpty((await good.Content.ReadFromJsonAsync<ApiFactory.LoginResult>())!.Token));

        // 7. setting it up again while on is refused
        var again = await client.PostAsync("/api/Auth/SetupMfa", null);
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    private record SetupResult(string Secret, string QrUri);
}
