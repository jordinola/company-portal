using CompanyPortal.Domain.Companies;

namespace CompanyPortal.UnitTests.Domain;

public class WebsiteAddressTests
{
    [Theory]
    [InlineData("https://www.example.com", "example.com")]
    [InlineData("http://example.com", "example.com")]
    [InlineData("  https://shop.example.com  ", "shop.example.com")]
    [InlineData("HTTPS://WWW.Example.COM:8080/about?x=1", "example.com")]
    public void TryParse_ValidUrl_ReturnsDomain(string url, string domain)
    {
        Assert.True(WebsiteAddress.TryParse(url, out var address));
        Assert.Equal(domain, address.Domain);
        Assert.Equal(url.Trim(), address.Url);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not a url")]
    [InlineData("www.example.com")]
    [InlineData("ftp://example.com")]
    [InlineData("https://localhost")]
    [InlineData("https://192.168.0.1")]
    [InlineData("https://[::1]")]
    [InlineData("https://user:pass@example.com")]
    [InlineData("https://example..com")]
    public void TryParse_InvalidUrl_ReturnsFalse(string? url) =>
        Assert.False(WebsiteAddress.TryParse(url, out _));

    [Fact]
    public void TryParse_UrlOverMaxLength_ReturnsFalse() =>
        Assert.False(WebsiteAddress.TryParse("https://example.com/" + new string('a', 2048), out _));
}
