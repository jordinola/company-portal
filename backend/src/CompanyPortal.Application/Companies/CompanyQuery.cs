namespace CompanyPortal.Application.Companies;

/// <summary>Without <paramref name="SortBy"/>, results are newest first, or by relevance when searching.</summary>
public record CompanyQuery(
    string? Name = null,
    string? Domain = null,
    string? Search = null,
    CompanySortField? SortBy = null,
    SortDirection SortDirection = SortDirection.Asc,
    int Page = 1,
    int PageSize = CompanyQuery.DefaultPageSize)
{
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;
}
