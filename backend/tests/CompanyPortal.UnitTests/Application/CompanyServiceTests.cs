using CompanyPortal.Application;
using CompanyPortal.Application.Companies;
using CompanyPortal.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace CompanyPortal.UnitTests.Application;

public sealed class CompanyServiceTests : IDisposable
{
    private readonly ServiceProvider _provider;
    private readonly ICompanyService _service;

    public CompanyServiceTests()
    {
        _provider = new ServiceCollection()
            .AddLogging()
            .AddApplication()
            .AddInfrastructure()
            .BuildServiceProvider();
        _service = _provider.GetRequiredService<ICompanyService>();
    }

    public void Dispose() => _provider.Dispose();

    [Fact]
    public async Task CreateAsync_ValidCompany_StoresAndReturnsIt()
    {
        var result = await Create("Acme", "https://www.acme.com");

        Assert.True(result.IsSuccess);
        Assert.Equal("acme.com", result.Value.Domain);
        Assert.Equal(result.Value, await _service.GetByIdAsync(result.Value.Id, CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_NameTooShortAfterTrimming_FailsOnName()
    {
        var result = await Create("  a  ", "https://acme.com");

        Assert.Equal(["name"], result.Errors.Keys);
    }

    [Fact]
    public async Task CreateAsync_InvalidUrl_FailsOnWebsiteUrl()
    {
        var result = await Create("Acme", "nope");

        Assert.Equal(["websiteUrl"], result.Errors.Keys);
    }

    [Fact]
    public async Task CreateAsync_BothInvalid_ReturnsBothErrors()
    {
        var result = await Create("a", "nope");

        Assert.Equal(["name", "websiteUrl"], result.Errors.Keys.Order());
    }

    [Fact]
    public async Task CreateAsync_UnrelatedName_FailsOnNameAndStoresNothing()
    {
        var result = await Create("Acme", "https://example.com");

        Assert.False(result.IsSuccess);
        Assert.Contains("example.com", Assert.Single(result.Errors["name"]));
        Assert.Equal(0, (await List(new CompanyQuery())).TotalCount);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownId_ReturnsNull() =>
        Assert.Null(await _service.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));

    [Fact]
    public async Task ListAsync_BlankParameters_AreIgnored()
    {
        await Create("Acme", "https://acme.com");
        await Create("Globex", "https://globex.com");

        Assert.Equal(2, (await List(new CompanyQuery("  ", "", " "))).TotalCount);
    }

    [Fact]
    public async Task ListAsync_Search_OrdersByRelevance()
    {
        await Create("Acme", "https://acme.com");
        await Create("Acme Widgets", "https://acmewidgets.com");
        await Create("Globex", "https://globex.com");

        var list = await List(new CompanyQuery(Search: " acme "));

        Assert.Equal(["Acme", "Acme Widgets"], list.Items.Select(c => c.Name));
        Assert.Equal(2, list.TotalCount);
    }

    [Fact]
    public async Task ListAsync_SearchWithDomainFilter_AppliesBoth()
    {
        await Create("Acme", "https://acme.com");
        await Create("Acme Europe", "https://acme.de");

        var list = await List(new CompanyQuery(Domain: ".de", Search: "acme"));

        Assert.Equal(["Acme Europe"], list.Items.Select(c => c.Name));
    }

    [Fact]
    public async Task ListAsync_NoSortBy_NewestFirst()
    {
        await Create("Acme", "https://acme.com");
        await Task.Delay(5);
        await Create("Globex", "https://globex.com");

        var list = await List(new CompanyQuery());

        Assert.Equal(["Globex", "Acme"], list.Items.Select(c => c.Name));
        Assert.Equal((1, 10), (list.Page, list.PageSize));
    }

    [Fact]
    public async Task ListAsync_SearchWithoutSortBy_KeepsRelevanceOrder()
    {
        await Create("Zeta Acme", "https://zetaacme.com");
        await Create("Acme", "https://acme.com");

        var list = await List(new CompanyQuery(Search: "acme"));

        Assert.Equal(["Acme", "Zeta Acme"], list.Items.Select(c => c.Name));
    }

    [Fact]
    public async Task ListAsync_SearchWithSortBy_SortsMatchesOnly()
    {
        await Create("Acme", "https://acme.com");
        await Create("Zeta Acme", "https://zetaacme.com");
        await Create("Globex", "https://globex.com");

        var list = await List(new CompanyQuery(
            Search: "acme", SortBy: CompanySortField.Name, SortDirection: SortDirection.Desc));

        Assert.Equal(["Zeta Acme", "Acme"], list.Items.Select(c => c.Name));
    }

    [Fact]
    public async Task ListAsync_SearchSecondPage_PagesAfterRanking()
    {
        await Create("Zeta Acme", "https://zetaacme.com");
        await Create("Acme", "https://acme.com");
        await Create("Globex", "https://globex.com");

        var list = await List(new CompanyQuery(Search: "acme", Page: 2, PageSize: 1));

        Assert.Equal(["Zeta Acme"], list.Items.Select(c => c.Name));
        Assert.Equal(2, list.TotalCount);
    }

    private Task<CompanyPortal.Application.Common.Result<CompanyResponse>> Create(string name, string url) =>
        _service.CreateAsync(new CreateCompanyRequest { Name = name, WebsiteUrl = url }, CancellationToken.None);

    private Task<CompanyListResponse> List(CompanyQuery query) =>
        _service.ListAsync(query, CancellationToken.None);
}
