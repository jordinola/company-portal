using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CompanyPortal.Api.Tests;

public class OpenApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task OpenApi_Enabled_DescribesCompanyRoutes()
    {
        using var client = CreateClient("Development");

        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        var paths = document.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/api/companies", out _));
        Assert.True(paths.TryGetProperty("/api/companies/{id}", out _));
    }

    [Fact]
    public async Task SwaggerUi_Enabled_Returns200()
    {
        using var client = CreateClient("Development");

        var response = await client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/openapi/v1.json")]
    [InlineData("/swagger/index.html")]
    public async Task OpenApi_Disabled_Returns404(string url)
    {
        using var client = CreateClient("Production");

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private HttpClient CreateClient(string environment) => factory
        .WithWebHostBuilder(builder => builder.UseEnvironment(environment))
        .CreateClient();
}
