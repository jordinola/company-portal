using CompanyPortal.Domain.Companies;

namespace CompanyPortal.Application.Companies;

/// <summary>One page of companies, plus how many there are across all pages.</summary>
public sealed record CompanyPage(IReadOnlyList<Company> Items, int TotalCount)
{
    /// <summary>Cuts page number <paramref name="page"/> (from 1) out of an ordered list.</summary>
    public static CompanyPage From(IReadOnlyList<Company> ordered, int page, int pageSize)
    {
        // long, so a huge page number can't overflow into a negative skip and return the first page.
        var skip = (long)(page - 1) * pageSize;
        IReadOnlyList<Company> items = skip >= ordered.Count ? [] : ordered.Skip((int)skip).Take(pageSize).ToList();

        return new CompanyPage(items, ordered.Count);
    }
}
