using System.Globalization;
using CompanyPortal.Domain.Text;

namespace CompanyPortal.Domain.Companies;

/// <summary>Compares the company name with the main label of the website's domain. No network calls.</summary>
public sealed class DomainNameRelevancePolicy : INameRelevancePolicy
{
    private const double MinimumSimilarity = 0.8;

    // In shorter names a single different letter makes another word: "apple" and "ample".
    private const int MinimumLengthForSimilarity = 6;

    private static readonly HashSet<string> StopWords = ["the", "and", "of"];

    private static readonly HashSet<string> LegalSuffixes =
        ["inc", "llc", "ltd", "limited", "corp", "corporation", "co", "company", "gmbh", "plc"];

    // Words so common that sharing only one of them says nothing: "Bank of Siena" and "bankofamerica".
    private static readonly HashSet<string> GenericWords =
        ["american", "bank", "city", "digital", "first", "general", "global", "group", "international", "national",
         "new", "united"];

    public bool IsRelevant(string name, WebsiteAddress website)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(website);

        var allWords = SplitIntoWords(name);
        var words = WithoutNoise(allWords, StopWords);
        if (words.Count == 0)
        {
            return false;
        }

        var label = MainLabel(website);
        var joined = string.Concat(words);
        var onlyAGenericWord = words.Count > 1 && GenericWords.Contains(label);

        return joined == label
            || StartsOrEndsWith(label, joined)
            || (!onlyAGenericWord && label.Length >= 3 && IsLeadingWords(label, words))
            || (!onlyAGenericWord && label.Length >= 4 && words.Contains(label))
            || (!GenericWords.Contains(words[0]) && StartsOrEndsWith(label, words[0]))
            || IsInitials(label, words, allWords)
            || (joined.Length >= MinimumLengthForSimilarity
                && TextSimilarity.Ratio(joined, label) >= MinimumSimilarity);
    }

    // Short or mid-domain fragments match by accident: "ace" is inside "facebook".
    private static bool StartsOrEndsWith(string label, string part) =>
        part.Length >= 4
        && (label.StartsWith(part, StringComparison.Ordinal) || label.EndsWith(part, StringComparison.Ordinal));

    // True when the label is the first one or more whole words: "acme" for "Acme Widgets", never "mic" for "Microsoft".
    private static bool IsLeadingWords(string label, List<string> words) =>
        Enumerable.Range(1, words.Count).Any(count => string.Concat(words.Take(count)) == label);

    private static bool IsInitials(string label, List<string> words, List<string> allWords)
    {
        if (words.Count < 2)
        {
            return false;
        }

        // "Johnson & Johnson" is also written "jnj".
        var withAnd = WithoutNoise(allWords, ["the", "of"]);
        return label == string.Concat(words.Select(word => word[0]))
            || label == string.Concat(withAnd.Select(word => word == "and" ? 'n' : word[0]));
    }

    private static List<string> SplitIntoWords(string name)
    {
#pragma warning disable CA1308 // Comparison is against lowercase domains.
        var normalized = TextNormalizer.RemoveAccents(name.ToLowerInvariant());
#pragma warning restore CA1308
        var cleaned = normalized
            .Replace("'", string.Empty, StringComparison.Ordinal)
            .Replace("’", string.Empty, StringComparison.Ordinal)
            .Replace("&", " and ", StringComparison.Ordinal);

        return new string(cleaned.Select(c => char.IsLetterOrDigit(c) ? c : ' ').ToArray())
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .ToList();
    }

    // Drops filler words and trailing legal suffixes, unless that would leave nothing.
    private static List<string> WithoutNoise(List<string> allWords, HashSet<string> fillerWords)
    {
        var words = allWords.Where(word => !fillerWords.Contains(word)).ToList();
        while (words.Count > 0 && LegalSuffixes.Contains(words[^1]))
        {
            words.RemoveAt(words.Count - 1);
        }

        return words.Count > 0 ? words : allWords;
    }

    // "shop.acme-widgets.co.uk" -> "acmewidgets"
    private static string MainLabel(WebsiteAddress website)
    {
        var label = DecodePunycode(website.DomainWithoutEnding.Split('.')[^1]);

        return TextNormalizer.RemoveAccents(label.Replace("-", string.Empty, StringComparison.Ordinal));
    }

    // "xn--nestl-fsa" -> "nestlé"
    private static string DecodePunycode(string label)
    {
        if (!label.StartsWith("xn--", StringComparison.Ordinal))
        {
            return label;
        }

        try
        {
            return new IdnMapping().GetUnicode(label);
        }
        catch (ArgumentException)
        {
            return label; // Not valid punycode, so compare it as written.
        }
    }
}
