namespace CompanyPortal.Application.Companies;

/// <summary>Partial, case-insensitive criteria. A null value means "don't filter on this".</summary>
public sealed record CompanyFilter(string? Name = null, string? Domain = null);
