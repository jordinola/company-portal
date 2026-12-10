using CompanyPortal.Application.Companies;
using CompanyPortal.Domain.Companies;
using CompanyPortal.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace CompanyPortal.UnitTests.Infrastructure;

public sealed class InMemoryCompanyRepositoryTests : IDisposable
{
    private readonly ServiceProvider _provider;
    private readonly ICompanyRepository _repository;

    public InMemoryCompanyRepositoryTests()
    {
        _provider = new ServiceCollection().AddInfrastructure().BuildServiceProvider();
        _repository = _provider.GetRequiredService<ICompanyRepository>();
    }

    public void Dispose() => _provider.Dispose();

    [Fact]
    public async Task GetByIdAsync_StoredCompany_ReturnsIt()
    {
        var company = await Add("Acme", "https://acme.com");

        Assert.Same(company, await _repository.GetByIdAsync(company.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetByIdAsync_UnknownId_ReturnsNull() =>
        Assert.Null(await _repository.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));

    [Fact]
    public async Task ListAsync_NoFilter_ReturnsNewestFirst()
    {
        await Add("Old", "https://old.com", minutesAgo: 10);
        await Add("New", "https://new.com");

        Assert.Equal(["New", "Old"], await Names(new CompanyFilter()));
    }

    [Fact]
    public async Task ListAsync_NameFilter_MatchesPartialIgnoringCase()
    {
        await Add("Acme", "https://acme.com");
        await Add("Globex", "https://globex.com");

        Assert.Equal(["Acme"], await Names(new CompanyFilter(Name: "CME")));
    }

    [Fact]
    public async Task ListAsync_DomainFilter_MatchesPartialHost()
    {
        await Add("Example", "https://www.example.com");
        await Add("Globex", "https://globex.com");

        Assert.Equal(["Example"], await Names(new CompanyFilter(Domain: "Example.com")));
    }

    [Theory]
    [InlineData("nestle")]
    [InlineData("NESTLÉ")]
    [InlineData("Nestle\u0301")] // the accent as a separate character
    public async Task ListAsync_Filters_IgnoreAccents(string term)
    {
        await Add("Nestlé", "https://nestlé.com");

        Assert.Equal(["Nestlé"], await Names(new CompanyFilter(Name: term)));
        Assert.Equal(["Nestlé"], await Names(new CompanyFilter(Domain: term)));
    }

    [Fact]
    public async Task ListAsync_BothFilters_RequiresBoth()
    {
        await Add("Acme", "https://acme.com");
        await Add("Acme Europe", "https://acme.de");

        Assert.Equal(["Acme Europe"], await Names(new CompanyFilter("acme", ".de")));
    }

    [Fact]
    public async Task ListAsync_NoMatch_ReturnsEmpty()
    {
        await Add("Acme", "https://acme.com");

        Assert.Empty(await Names(new CompanyFilter(Name: "zzz")));
    }

    [Fact]
    public async Task AddAsync_ConcurrentCalls_StoresAll()
    {
        await Parallel.ForEachAsync(
            Enumerable.Range(0, 500),
            async (i, _) => await Add($"Company {i}", "https://company.com"));

        Assert.Equal(500, (await Names(new CompanyFilter())).Length);
    }

    private async Task<Company> Add(string name, string url, int minutesAgo = 0)
    {
        Assert.True(WebsiteAddress.TryParse(url, out var website));
        var company = Company.Create(name, website, DateTimeOffset.UtcNow.AddMinutes(-minutesAgo));
        await _repository.AddAsync(company, CancellationToken.None);
        return company;
    }

    private async Task<string[]> Names(CompanyFilter filter) =>
        (await _repository.ListAsync(filter, CancellationToken.None)).Select(c => c.Name).ToArray();
}
