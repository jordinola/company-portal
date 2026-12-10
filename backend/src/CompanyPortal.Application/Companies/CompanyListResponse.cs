namespace CompanyPortal.Application.Companies;

public record CompanyListResponse(IReadOnlyList<CompanyResponse> Items, int TotalCount);
