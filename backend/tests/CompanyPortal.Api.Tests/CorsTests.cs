using Microsoft.AspNetCore.Mvc.Testing;

namespace CompanyPortal.Api.Tests;

public class CorsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string AllowOrigin = "Access-Control-Allow-Origin";

    [Fact]
    public async Task Preflight_AllowedOrigin_ReturnsCorsHeader()
    {
        var response = await Preflight("http://localhost:4200");

        Assert.Equal("http://localhost:4200", Assert.Single(response.Headers.GetValues(AllowOrigin)));
    }

    [Fact]
    public async Task Preflight_OtherOrigin_HasNoCorsHeader()
    {
        var response = await Preflight("http://evil.example");

        Assert.False(response.Headers.Contains(AllowOrigin));
    }

    [Fact]
    public async Task Preflight_Delete_IsAllowed()
    {
        var response = await Preflight("http://localhost:4200", "DELETE");

        Assert.Contains("DELETE", string.Join(',', response.Headers.GetValues("Access-Control-Allow-Methods")));
    }

    private async Task<HttpResponseMessage> Preflight(string origin, string method = "POST")
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/companies");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", method);
        request.Headers.Add("Access-Control-Request-Headers", "content-type");

        return await client.SendAsync(request);
    }
}
