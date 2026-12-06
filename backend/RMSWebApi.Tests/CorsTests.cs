using System.Net;

namespace RMSWebApi.Tests;

// A browser always sends an Origin header; the React app runs on localhost:5173.
public class CorsTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    public CorsTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Request_FromReactOrigin_IsAllowed()
    {
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/Branch/GetAll");
        req.Headers.Add("Origin", "http://localhost:5173");

        var res = await _factory.CreateClient().SendAsync(req);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("http://localhost:5173", res.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task Preflight_FromReactOrigin_IsAllowed()
    {
        var req = new HttpRequestMessage(HttpMethod.Options, "/api/Auth/Login");
        req.Headers.Add("Origin", "http://localhost:5173");
        req.Headers.Add("Access-Control-Request-Method", "POST");
        req.Headers.Add("Access-Control-Request-Headers", "content-type,authorization");

        var res = await _factory.CreateClient().SendAsync(req);

        Assert.True(res.IsSuccessStatusCode, $"preflight returned {(int)res.StatusCode}");
        Assert.Equal("http://localhost:5173", res.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }
}
