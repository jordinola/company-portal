using CompanyPortal.Domain.Companies;

namespace CompanyPortal.Application.Companies;

public static class CompanySorting
{
    private static readonly StringComparer Text = StringComparer.InvariantCultureIgnoreCase;

    /// <summary>Orders by the chosen field. Ties fall back to name, then id, so pages are stable.</summary>
    public static IEnumerable<Company> SortedBy(this IEnumerable<Company> companies, CompanySort sort)
    {
        ArgumentNullException.ThrowIfNull(sort);
        var descending = sort.Direction == SortDirection.Desc;

        var ordered = sort.Field switch
        {
            CompanySortField.Name => Order(companies, c => c.Name, Text, descending),
            CompanySortField.Domain => Order(companies, c => c.Website.Domain, Text, descending),
            CompanySortField.CreatedAt => Order(companies, c => c.CreatedAt, Comparer<DateTimeOffset>.Default, descending),
            _ => throw new ArgumentOutOfRangeException(nameof(sort), sort.Field, "Unknown sort field."),
        };

        return ordered.ThenBy(c => c.Name, Text).ThenBy(c => c.Id);
    }

    private static IOrderedEnumerable<Company> Order<TKey>(
        IEnumerable<Company> companies, Func<Company, TKey> key, IComparer<TKey> comparer, bool descending) =>
        descending ? companies.OrderByDescending(key, comparer) : companies.OrderBy(key, comparer);
}
