namespace CompanyPortal.Application.Companies;

/// <summary><paramref name="TotalCount"/> counts every match, not only the ones on this page.</summary>
public record CompanyListResponse(IReadOnlyList<CompanyResponse> Items, int TotalCount, int Page, int PageSize);
