using CompanyPortal.Domain.Companies;

namespace CompanyPortal.UnitTests.Domain;

public class DomainNameRelevancePolicyTests
{
    [Theory]
    [InlineData("Acme", "https://acme.com")]
    [InlineData("Acme", "https://getacme.com")]
    [InlineData("Acme Widgets", "https://www.acme-widgets.co.uk")]
    [InlineData("Acme Widgets", "https://acme.com")]
    [InlineData("Bank of Siena", "https://siena.it")]
    [InlineData("Smith Plumbing", "https://smithservices.com")]
    [InlineData("International Business Machines", "https://ibm.com")]
    [InlineData("Procter & Gamble Co.", "https://pg.com")]
    [InlineData("Flickr", "https://flicker.com")]
    [InlineData("Acme Inc.", "https://acme.com")]
    [InlineData("McDonald's", "https://mcdonalds.com")]
    [InlineData("Acme", "https://shop.acme.com")]
    [InlineData("Nestlé", "https://nestle.com")]
    [InlineData("Nestle", "https://nestlé.com")]
    [InlineData("Acme Widgets Europe", "https://acmewidgets.com")] // domain is the first two words
    [InlineData("IBM Consulting", "https://ibm.com")]
    [InlineData("Johnson & Johnson", "https://jnj.com")] // "&" read as "n"
    [InlineData("Acme", "https://acme.ne.jp")]
    [InlineData("Nestlé", "https://xn--nestl-fsa.com")] // punycode for nestlé.com
    [InlineData("Global Widgets", "https://globalwidgets.com")]
    public void IsRelevant_RelatedName_ReturnsTrue(string name, string url) =>
        Assert.True(IsRelevant(name, url));

    [Theory]
    [InlineData("Acme", "https://example.com")]
    [InlineData("Acme", "https://acme.unrelated.com")] // subdomains are ignored
    [InlineData("Alphabet", "https://abc.xyz")] // known limit
    [InlineData("Tony's Pizza", "https://izz.com")] // mid-word fragment
    [InlineData("!!!", "https://example.com")]
    [InlineData("---", "https://example.com")]
    [InlineData("The Company", "https://example.com")]
    [InlineData("Ace", "https://facebook.com")] // fragment in the middle
    [InlineData("Art", "https://walmart.com")] // too short to match part of a domain
    [InlineData("Book", "https://facebooks.com")] // fragment in the middle, longer name
    [InlineData("Microsoft", "https://mic.com")] // domain cuts a word in half
    [InlineData("Bank of Siena", "https://bankofamerica.com")] // only a generic word in common
    [InlineData("Global Widgets", "https://globalsources.com")]
    [InlineData("Global Widgets", "https://global.com")]
    [InlineData("Apple", "https://ample.com")] // too short for a spelling match
    public void IsRelevant_UnrelatedName_ReturnsFalse(string name, string url) =>
        Assert.False(IsRelevant(name, url));

    private static bool IsRelevant(string name, string url)
    {
        Assert.True(WebsiteAddress.TryParse(url, out var website));
        return new DomainNameRelevancePolicy().IsRelevant(name, website);
    }
}
