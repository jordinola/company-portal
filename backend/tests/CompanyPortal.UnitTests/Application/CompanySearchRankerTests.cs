using CompanyPortal.Application.Companies;
using CompanyPortal.Domain.Companies;

namespace CompanyPortal.UnitTests.Application;

public class CompanySearchRankerTests
{
    [Theory]
    [InlineData("Acme", "https://acme.com", "acme", 100)]
    [InlineData("Acme Widgets", "https://acme.com", "acme", 80)]
    [InlineData("The Acme Group", "https://acme.com", "acme", 70)]
    [InlineData("Superacme", "https://superacme.com", "acme", 60)]
    [InlineData("Widgets", "https://acmewidgets.com", "acme", 50)]
    [InlineData("Widgets", "https://getacmewidgets.com", "acme", 40)]
    [InlineData("Acme Widgets", "https://acme.com", "acne", 20)]
    [InlineData("Globex", "https://globex.com", "acme", 0)]
    [InlineData("Globex", "https://globex.com", "com", 0)] // the ending is not searched
    [InlineData("Globex", "https://globex.co.uk", "uk", 0)]
    [InlineData("Widgets", "https://acme.com", "acme.com", 50)] // unless the term includes a dot
    [InlineData("Acme Widgets", "https://acme.com", "acme widgts", 20)] // typo across several words
    [InlineData("Acme Widgets", "https://acme.com", "acme rockets", 0)]
    [InlineData("Nestlé", "https://nestle.com", "nestle", 100)] // accents ignored
    [InlineData("Nestle", "https://nestle.com", "Nestlé", 100)]
    public void Score_Match_ReturnsExpected(string name, string url, string term, int expected) =>
        Assert.Equal(expected, CompanySearchRanker.Score(Make(name, url), term));

    [Fact]
    public void Rank_MixedMatches_OrdersByScoreThenNameAndDropsNonMatches()
    {
        Company[] companies =
        [
            Make("Zeta Acme", "https://zeta.com"),
            Make("Alpha Acme", "https://alpha.com"),
            Make("Acme", "https://acme.com"),
            Make("Globex", "https://globex.com"),
        ];

        var ranked = CompanySearchRanker.Rank(companies, "ACME");

        Assert.Equal(["Acme", "Alpha Acme", "Zeta Acme"], ranked.Select(c => c.Name));
    }

    private static Company Make(string name, string url)
    {
        Assert.True(WebsiteAddress.TryParse(url, out var website));
        return Company.Create(name, website, DateTimeOffset.UtcNow);
    }
}
