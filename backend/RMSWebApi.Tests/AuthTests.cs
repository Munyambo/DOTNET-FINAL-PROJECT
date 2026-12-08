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

        // 4. the QR code is not shown again once MFA is on
        var qr = await client.GetAsync("/api/Auth/MfaQrCode");
        Assert.Equal(HttpStatusCode.BadRequest, qr.StatusCode);

        // 5. login without a code asks for one
        var anon = _factory.CreateClient();
        var noCode = await anon.PostAsJsonAsync("/api/Auth/Login", new LoginRequest { Email = email, Password = "secret123" });
        Assert.True((await noCode.Content.ReadFromJsonAsync<ApiFactory.LoginResult>())!.MfaRequired);

        // (the code used to enable MFA is spent, so log in with the next one)
        string NextCode() => new Totp(Base32Encoding.ToBytes(secret)).ComputeTotp(DateTime.UtcNow.AddSeconds(30));

        // 6. wrong code is refused, right code gives a token
        var wrong = await anon.PostAsJsonAsync("/api/Auth/Login", new LoginRequest { Email = email, Password = "secret123", Code = "000000" });
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        var used = NextCode();
        var good = await anon.PostAsJsonAsync("/api/Auth/Login", new LoginRequest { Email = email, Password = "secret123", Code = used });
        Assert.Equal(HttpStatusCode.OK, good.StatusCode);
        Assert.False(string.IsNullOrEmpty((await good.Content.ReadFromJsonAsync<ApiFactory.LoginResult>())!.Token));

        // the same code does not work a second time
        var reused = await anon.PostAsJsonAsync("/api/Auth/Login", new LoginRequest { Email = email, Password = "secret123", Code = used });
        Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode);

        // 7. setting it up again while on is refused
        var again = await client.PostAsync("/api/Auth/SetupMfa", null);
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact]
    public async Task Mfa_FiveWrongCodes_LocksMfaForAWhile()
    {
        var client = await _factory.CustomerClientAsync("mfa-lock@test.com");
        var setup = await client.PostAsync("/api/Auth/SetupMfa", null);
        var secret = (await setup.Content.ReadFromJsonAsync<SetupResult>())!.Secret;

        // 5 wrong codes: each one is just "wrong"
        for (int i = 0; i < 5; i++)
        {
            var wrong = await client.PostAsJsonAsync("/api/Auth/EnableMfa", new MfaCodeRequest { Code = "000000" });
            Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        }

        // now MFA is locked: even the RIGHT code is refused for a while
        var rightCode = new Totp(Base32Encoding.ToBytes(secret)).ComputeTotp();
        var locked = await client.PostAsJsonAsync("/api/Auth/EnableMfa", new MfaCodeRequest { Code = rightCode });
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
    }

    // registers a customer, turns MFA on and returns their client and secret
    private async Task<(HttpClient Client, string Secret)> MfaCustomerAsync(string email)
    {
        var client = await _factory.CustomerClientAsync(email);

        // before it is on, the QR code image is available
        var secret = (await (await client.PostAsync("/api/Auth/SetupMfa", null)).Content.ReadFromJsonAsync<SetupResult>())!.Secret;
        var qr = await client.GetAsync("/api/Auth/MfaQrCode");
        Assert.Equal("image/png", qr.Content.Headers.ContentType!.MediaType);

        var code = new Totp(Base32Encoding.ToBytes(secret)).ComputeTotp();
        (await client.PostAsJsonAsync("/api/Auth/EnableMfa", new MfaCodeRequest { Code = code })).EnsureSuccessStatusCode();
        return (client, secret);
    }

    private async Task<ApiFactory.LoginResult> PasswordLoginAsync(string email)
    {
        var res = await _factory.CreateClient().PostAsJsonAsync("/api/Auth/Login", new LoginRequest { Email = email, Password = "secret123" });
        return (await res.Content.ReadFromJsonAsync<ApiFactory.LoginResult>())!;
    }

    [Fact]
    public async Task DisableMfa_NeedsPasswordAndCode()
    {
        var email = "mfa-off@test.com";
        var (client, secret) = await MfaCustomerAsync(email);
        var next = new Totp(Base32Encoding.ToBytes(secret)).ComputeTotp(DateTime.UtcNow.AddSeconds(30));
        Assert.Contains("\"mfaEnabled\":true", await client.GetStringAsync("/api/Auth/Me"));

        var wrong = await client.PostAsJsonAsync("/api/Auth/DisableMfa", new DisableMfaRequest { Password = "nope-nope", Code = next });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

        var ok = await client.PostAsJsonAsync("/api/Auth/DisableMfa", new DisableMfaRequest { Password = "secret123", Code = next });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.False((await PasswordLoginAsync(email)).MfaRequired);
    }

    [Fact]
    public async Task ResetMfa_ByAdmin_TurnsItOff()
    {
        var email = "mfa-reset@test.com";
        var (client, _) = await MfaCustomerAsync(email);
        var userId = (await client.GetFromJsonAsync<MeResult>("/api/Auth/Me"))!.UserId;

        // a customer cannot reset anyone
        var forbidden = await client.PutAsync($"/api/Auth/ResetMfa/{userId}", null);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var admin = await _factory.AdminClientAsync();
        var ok = await admin.PutAsync($"/api/Auth/ResetMfa/{userId}", null);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.False((await PasswordLoginAsync(email)).MfaRequired);

        // an admin account is not reset this way
        var adminId = (await admin.GetFromJsonAsync<MeResult>("/api/Auth/Me"))!.UserId;
        var refused = await admin.PutAsync($"/api/Auth/ResetMfa/{adminId}", null);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
    }

    private record MeResult(Guid UserId);
    private record SetupResult(string Secret, string QrUri);
}
