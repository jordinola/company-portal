using CompanyPortal.Domain.Companies;

namespace CompanyPortal.UnitTests.Domain;

public class CompanyTests
{
    [Fact]
    public void Create_ValidInput_TrimsNameAndAssignsId()
    {
        var now = DateTimeOffset.UtcNow;

        var company = Company.Create("  Acme  ", Website(), now);

        Assert.Equal("Acme", company.Name);
        Assert.NotEqual(Guid.Empty, company.Id);
        Assert.Equal(now, company.CreatedAt);
    }

    [Theory]
    [InlineData("  ab  ")]
    [InlineData("   ")]
    public void Create_NameTooShortAfterTrimming_Throws(string name) =>
        Assert.Throws<ArgumentException>(() => Company.Create(name, Website(), DateTimeOffset.UtcNow));

    [Fact]
    public void Create_NameOver100Characters_Throws() =>
        Assert.Throws<ArgumentException>(() => Company.Create(new string('a', 101), Website(), DateTimeOffset.UtcNow));

    private static WebsiteAddress Website()
    {
        Assert.True(WebsiteAddress.TryParse("https://acme.com", out var website));
        return website;
    }
}
