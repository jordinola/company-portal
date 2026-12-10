namespace CompanyPortal.Application.Companies;

public record CompanyResponse(Guid Id, string Name, string WebsiteUrl, string Domain, DateTimeOffset CreatedAt);
