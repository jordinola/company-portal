using CompanyPortal.Application.Common;
using CompanyPortal.Domain.Companies;
using Microsoft.Extensions.Logging;

namespace CompanyPortal.Application.Companies;

internal sealed partial class CompanyService(
    ICompanyRepository repository,
    INameRelevancePolicy relevancePolicy,
    TimeProvider timeProvider,
    ILogger<CompanyService> logger) : ICompanyService
{
    private const string NameField = "name";
    private const string WebsiteUrlField = "websiteUrl";

    public async Task<Result<CompanyResponse>> CreateAsync(
        CreateCompanyRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        var errors = new Dictionary<string, string[]>();

        if (name.Length is < Company.NameMinLength or > Company.NameMaxLength)
        {
            errors[NameField] =
                [$"Company name must be between {Company.NameMinLength} and {Company.NameMaxLength} characters."];
        }

        if (!WebsiteAddress.TryParse(request.WebsiteUrl, out var website))
        {
            errors[WebsiteUrlField] =
                ["Website URL must be a valid http or https address, for example https://www.example.com."];
        }

        // Relevance only makes sense once both fields are valid on their own.
        if (errors.Count == 0 && !relevancePolicy.IsRelevant(name, website!))
        {
            errors[NameField] =
                [$"Company name does not appear to be related to the website domain '{website!.Domain}'."];
        }

        if (errors.Count > 0)
        {
            LogSubmissionRejected(errors.Keys);
            return Result<CompanyResponse>.Failure(errors);
        }

        var company = Company.Create(name, website!, timeProvider.GetUtcNow());
        await repository.AddAsync(company, cancellationToken);
        LogCompanyCreated(company.Id, company.Website.Domain);

        return Result<CompanyResponse>.Success(ToResponse(company));
    }

    public async Task<CompanyResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var company = await repository.GetByIdAsync(id, cancellationToken);
        if (company is null)
        {
            LogCompanyNotFound(id);
            return null;
        }

        return ToResponse(company);
    }

    public async Task<CompanyListResponse> ListAsync(CompanyQuery query, CancellationToken cancellationToken)
    {
        var filter = new CompanyFilter(Clean(query.Name), Clean(query.Domain));
        var companies = await repository.ListAsync(filter, cancellationToken);

        var search = Clean(query.Search);
        if (search is not null)
        {
            companies = CompanySearchRanker.Rank(companies, search);
            LogSearchRun(search, companies.Count);
        }

        var items = companies.Select(ToResponse).ToList();
        return new CompanyListResponse(items, items.Count);
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static CompanyResponse ToResponse(Company company) =>
        new(company.Id, company.Name, company.Website.Url, company.Website.Domain, company.CreatedAt);

    [LoggerMessage(Level = LogLevel.Information, Message = "Company created: {CompanyId} ({Domain})")]
    private partial void LogCompanyCreated(Guid companyId, string domain);

    [LoggerMessage(Level = LogLevel.Information, Message = "Company submission rejected. Invalid fields: {Fields}")]
    private partial void LogSubmissionRejected(IEnumerable<string> fields);

    [LoggerMessage(Level = LogLevel.Information, Message = "Company not found: {CompanyId}")]
    private partial void LogCompanyNotFound(Guid companyId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Search for {SearchTerm} returned {ResultCount} companies")]
    private partial void LogSearchRun(string searchTerm, int resultCount);
}
