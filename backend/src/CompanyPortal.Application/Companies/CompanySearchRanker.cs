using CompanyPortal.Domain.Companies;
using CompanyPortal.Domain.Text;

namespace CompanyPortal.Application.Companies;

/// <summary>Scores how well a company matches a search term. The best matching rule wins.</summary>
public static class CompanySearchRanker
{
    private const double MinimumTypoSimilarity = 0.75;
    private const StringComparison IgnoreCase = StringComparison.OrdinalIgnoreCase;

    public static IReadOnlyList<Company> Rank(IEnumerable<Company> companies, string term) =>
        companies
            .Select(company => (Company: company, Score: Score(company, term)))
            .Where(match => match.Score > 0)
            .OrderByDescending(match => match.Score)
            .ThenBy(match => match.Company.Name, StringComparer.OrdinalIgnoreCase)
            .Select(match => match.Company)
            .ToList();

    public static int Score(Company company, string term)
    {
        ArgumentNullException.ThrowIfNull(company);
        ArgumentNullException.ThrowIfNull(term);

        term = TextNormalizer.RemoveAccents(term);
        var name = TextNormalizer.RemoveAccents(company.Name);
        var words = SplitIntoWords(name);

        // Without a dot the ending is ignored, or "com" would match nearly every company.
        var domain = TextNormalizer.RemoveAccents(
            term.Contains('.', StringComparison.Ordinal)
                ? company.Website.Domain
                : company.Website.DomainWithoutEnding);

        if (name.Equals(term, IgnoreCase))
        {
            return 100;
        }

        if (name.StartsWith(term, IgnoreCase))
        {
            return 80;
        }

        if (words.Skip(1).Any(word => word.StartsWith(term, IgnoreCase)))
        {
            return 70;
        }

        if (name.Contains(term, IgnoreCase))
        {
            return 60;
        }

        if (domain.StartsWith(term, IgnoreCase))
        {
            return 50;
        }

        if (domain.Contains(term, IgnoreCase))
        {
            return 40;
        }

        // Every word typed has to resemble some word in the name.
        var termWords = SplitIntoWords(term);
        return termWords.Length > 0 && termWords.All(typed => words.Any(word => IsTypoOf(word, typed))) ? 20 : 0;
    }

    private static string[] SplitIntoWords(string value) =>
        value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

#pragma warning disable CA1308 // Lowercasing is only used to compare the two strings.
    private static bool IsTypoOf(string word, string term) =>
        TextSimilarity.Ratio(word.ToLowerInvariant(), term.ToLowerInvariant()) >= MinimumTypoSimilarity;
#pragma warning restore CA1308
}
