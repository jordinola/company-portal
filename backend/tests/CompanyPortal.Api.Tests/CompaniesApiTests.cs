using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

namespace CompanyPortal.Api.Tests;

// A new factory per test, so every test starts with an empty store.
public sealed class CompaniesApiTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory = new();
    private readonly HttpClient _client;

    public CompaniesApiTests() => _client = _factory.CreateClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Post_ValidCompany_Returns201WithLocation()
    {
        var response = await Post("Acme", "https://www.acme.com");
        var created = await Json(response);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var fetched = await _client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        Assert.Equal(
            created.GetProperty("id").GetString(),
            (await Json(fetched)).GetProperty("id").GetString());
    }

    [Fact]
    public async Task Post_UnrelatedName_Returns400WithNameError()
    {
        var response = await Post("Acme", "https://example.com");

        Assert.Equal(["name"], await ErrorKeys(response));
    }

    [Fact]
    public async Task Post_MissingFields_Returns400WithCamelCaseKeys()
    {
        var response = await _client.PostAsJsonAsync("/api/companies", new { });

        Assert.Equal(["name", "websiteUrl"], await ErrorKeys(response));
    }

    [Fact]
    public async Task Post_MissingFields_ReturnsOneMessagePerField()
    {
        var response = await _client.PostAsJsonAsync("/api/companies", new { });
        var errors = (await Json(response)).GetProperty("errors");

        Assert.Equal("Company name is required.", Assert.Single(errors.GetProperty("name").EnumerateArray()).GetString());
        Assert.Equal("Website URL is required.", Assert.Single(errors.GetProperty("websiteUrl").EnumerateArray()).GetString());
    }

    [Fact]
    public async Task Post_WrongJsonType_ReturnsErrorOnThatField()
    {
        var response = await _client.PostAsJsonAsync("/api/companies", new { name = 123, websiteUrl = "https://acme.com" });
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(["name"], await ErrorKeys(response));
        Assert.DoesNotContain("System.", body);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("[]")]
    public async Task Post_UnreadableBody_ReturnsErrorOnBody(string json)
    {
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/companies", content);

        Assert.Equal(["body"], await ErrorKeys(response));
        Assert.DoesNotContain("System.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Post_NameAtMaxLengthWithSurroundingSpaces_Returns201()
    {
        var name = "Acme " + new string('a', 95);

        var response = await Post($"  {name}  ", "https://acme.com");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(name, (await Json(response)).GetProperty("name").GetString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("     ")]
    public async Task Post_BlankName_ReturnsOnlyTheRequiredMessage(string name)
    {
        var response = await Post(name, "https://acme.com");
        var errors = (await Json(response)).GetProperty("errors");

        Assert.Equal("Company name is required.", Assert.Single(errors.GetProperty("name").EnumerateArray()).GetString());
    }

    [Fact]
    public async Task Post_RejectedBeforeReachingTheService_IsLogged()
    {
        var logs = new CapturingLoggerProvider();
        using var factory = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureLogging(logging => logging.AddProvider(logs)));
        using var client = factory.CreateClient();

        await client.PostAsJsonAsync("/api/companies", new { });

        Assert.Contains(logs.Messages, m => m.StartsWith("Request rejected", StringComparison.Ordinal)
            && m.Contains("websiteUrl", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Post_InvalidUrl_Returns400WithWebsiteUrlError()
    {
        var response = await Post("Acme", "not-a-url");

        Assert.Equal(["websiteUrl"], await ErrorKeys(response));
    }

    [Fact]
    public async Task Post_MalformedJson_Returns400()
    {
        using var content = new StringContent("{ \"name\": ", Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/companies", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Get_NoCompanies_Returns200WithEmptyList()
    {
        var response = await _client.GetAsync("/api/companies");
        var body = await Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, body.GetProperty("items").GetArrayLength());
        Assert.Equal(0, body.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Get_NameAndDomainFilters_ReturnsMatches()
    {
        await Post("Acme", "https://acme.com");
        await Post("Acme Europe", "https://acme.de");
        await Post("Globex", "https://globex.de");

        Assert.Equal(["Acme Europe"], await Names("/api/companies?name=acme&domain=.de"));
    }

    [Fact]
    public async Task Get_Search_ReturnsOrderedByRelevance()
    {
        await Post("Acme", "https://acme.com");
        await Post("Acme Widgets", "https://acmewidgets.com");
        await Post("Globex", "https://globex.com");

        Assert.Equal(["Acme", "Acme Widgets"], await Names("/api/companies?search=acme"));
    }

    [Theory]
    [InlineData("name")]
    [InlineData("domain")]
    [InlineData("search")]
    public async Task Get_ParameterOver100Characters_Returns400(string parameter)
    {
        var response = await _client.GetAsync($"/api/companies?{parameter}={new string('a', 101)}");

        Assert.Equal([parameter], await ErrorKeys(response));
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsProblemDetails404()
    {
        var response = await _client.GetAsync($"/api/companies/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetById_NotAGuid_Returns400()
    {
        var response = await _client.GetAsync("/api/companies/not-a-guid");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Delete_ExistingCompany_Returns204AndRemovesIt()
    {
        var location = (await Post("Acme", "https://acme.com")).Headers.Location!;

        var response = await _client.DeleteAsync(location);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(location)).StatusCode);
    }

    [Fact]
    public async Task Delete_UnknownId_ReturnsProblemDetails404()
    {
        var response = await _client.DeleteAsync($"/api/companies/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Delete_NotAGuid_Returns400()
    {
        var response = await _client.DeleteAsync("/api/companies/not-a-guid");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_SortAndPageParameters_ReturnsThatPage()
    {
        await Post("Acme", "https://acme.com");
        await Post("Globex", "https://globex.com");
        await Post("Initech", "https://initech.com");

        var body = await Json(await _client.GetAsync("/api/companies?sortBy=name&sortDirection=desc&page=2&pageSize=1"));

        Assert.Equal("Globex", body.GetProperty("items")[0].GetProperty("name").GetString());
        Assert.Equal(1, body.GetProperty("items").GetArrayLength());
        Assert.Equal(2, body.GetProperty("page").GetInt32());
        Assert.Equal(1, body.GetProperty("pageSize").GetInt32());
        Assert.Equal(3, body.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData("page", "0")]
    [InlineData("pageSize", "0")]
    [InlineData("pageSize", "101")]
    [InlineData("page", "abc")]
    [InlineData("sortBy", "colour")]
    [InlineData("sortDirection", "up")]
    public async Task Get_InvalidPagingOrSorting_Returns400OnThatParameter(string parameter, string value)
    {
        var response = await _client.GetAsync($"/api/companies?{parameter}={value}");

        Assert.Equal([parameter], await ErrorKeys(response));
    }

    private Task<HttpResponseMessage> Post(string name, string websiteUrl) =>
        _client.PostAsJsonAsync("/api/companies", new { name, websiteUrl });

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<string[]> ErrorKeys(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        return (await Json(response)).GetProperty("errors")
            .EnumerateObject()
            .Select(p => p.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    private async Task<string[]> Names(string url) =>
        (await Json(await _client.GetAsync(url))).GetProperty("items")
            .EnumerateArray()
            .Select(item => item.GetProperty("name").GetString()!)
            .ToArray();
}
