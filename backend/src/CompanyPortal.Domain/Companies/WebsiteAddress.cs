using System.Diagnostics.CodeAnalysis;

namespace CompanyPortal.Domain.Companies;

public sealed record WebsiteAddress
{
    public const int MaxLength = 2048;

    // Second-level endings used before a country code, as in "co.uk" or "ne.jp".
    private static readonly HashSet<string> SecondLevelEndings =
        ["co", "com", "org", "net", "gov", "edu", "ac", "ne", "or", "gob"];

    private WebsiteAddress(string url, string domain)
    {
        Url = url;
        Domain = domain;
    }

    /// <summary>The address as submitted, without surrounding whitespace.</summary>
    public string Url { get; }

    /// <summary>Lowercase host without a leading "www.".</summary>
    public string Domain { get; }

    /// <summary>The domain without ".com", ".co.uk" and the like: "shop.acme.co.uk" gives "shop.acme".</summary>
    public string DomainWithoutEnding
    {
        get
        {
            var labels = Domain.TrimEnd('.').Split('.');
            var endingLength = labels.Length > 2 && labels[^1].Length == 2 && SecondLevelEndings.Contains(labels[^2])
                ? 2
                : 1;

            return string.Join('.', labels[..^endingLength]);
        }
    }

    public static bool TryParse(string? value, [NotNullWhen(true)] out WebsiteAddress? address)
    {
        address = null;
        var url = value?.Trim();

        if (string.IsNullOrEmpty(url)
            || url.Length > MaxLength
            || !Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || uri.UserInfo.Length > 0
            || uri.HostNameType != UriHostNameType.Dns)
        {
            return false;
        }

        // Uri.Host (not IdnHost) keeps accented hosts readable.
#pragma warning disable CA1308 // Domains are conventionally lowercase.
        var host = uri.Host.ToLowerInvariant();
#pragma warning restore CA1308
        if (host.EndsWith('.'))
        {
            host = host[..^1];
        }

        var labels = host.Split('.');
        if (labels.Length < 2 || labels.Any(string.IsNullOrEmpty))
        {
            return false;
        }

        var domain = labels.Length > 2 && labels[0] == "www" ? string.Join('.', labels[1..]) : host;
        address = new WebsiteAddress(url, domain);
        return true;
    }
}
