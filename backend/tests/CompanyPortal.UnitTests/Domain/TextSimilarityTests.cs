using CompanyPortal.Domain.Text;

namespace CompanyPortal.UnitTests.Domain;

public class TextSimilarityTests
{
    [Theory]
    [InlineData("flickr", "flicker", 0.857)]
    [InlineData("acme", "acne", 0.75)]
    [InlineData("acme", "acme", 1.0)]
    [InlineData("", "", 0.0)]
    public void Ratio_TwoStrings_ReturnsSimilarity(string first, string second, double expected) =>
        Assert.Equal(expected, TextSimilarity.Ratio(first, second), precision: 3);
}
