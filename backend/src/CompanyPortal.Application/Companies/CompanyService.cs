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

    private static readonly CompanySort NewestFirst = new(CompanySortField.CreatedAt, SortDirection.Desc);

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

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await repository.DeleteAsync(id, cancellationToken);
        if (deleted)
        {
            LogCompanyDeleted(id);
        }
        else
        {
            LogCompanyNotFound(id);
        }

        return deleted;
    }

    public async Task<CompanyListResponse> ListAsync(CompanyQuery query, CancellationToken cancellationToken)
    {
        var filter = new CompanyFilter(Clean(query.Name), Clean(query.Domain));
        var sort = query.SortBy is { } field ? new CompanySort(field, query.SortDirection) : null;
        var search = Clean(query.Search);

        var page = search is null
            ? await repository.ListPageAsync(
                filter, sort ?? NewestFirst, query.Page, query.PageSize, cancellationToken)
            : await SearchAsync(filter, search, sort, query, cancellationToken);

        var items = page.Items.Select(ToResponse).ToList();
        return new CompanyListResponse(items, page.TotalCount, query.Page, query.PageSize);
    }

    // Relevance is scored here, so searching pages after ranking instead of in the repository.
    private async Task<CompanyPage> SearchAsync(
        CompanyFilter filter, string search, CompanySort? sort, CompanyQuery query, CancellationToken cancellationToken)
    {
        var matches = CompanySearchRanker.Rank(await repository.ListAsync(filter, cancellationToken), search);
        if (sort is not null)
        {
            matches = matches.SortedBy(sort).ToList();
        }

        LogSearchRun(search, matches.Count);
        return CompanyPage.From(matches, query.Page, query.PageSize);
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static CompanyResponse ToResponse(Company company) =>
        new(company.Id, company.Name, company.Website.Url, company.Website.Domain, company.CreatedAt);

    [LoggerMessage(Level = LogLevel.Information, Message = "Company created: {CompanyId} ({Domain})")]
    private partial void LogCompanyCreated(Guid companyId, string domain);

    [LoggerMessage(Level = LogLevel.Information, Message = "Company deleted: {CompanyId}")]
    private partial void LogCompanyDeleted(Guid companyId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Company submission rejected. Invalid fields: {Fields}")]
    private partial void LogSubmissionRejected(IEnumerable<string> fields);

    [LoggerMessage(Level = LogLevel.Information, Message = "Company not found: {CompanyId}")]
    private partial void LogCompanyNotFound(Guid companyId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Search for {SearchTerm} returned {ResultCount} companies")]
    private partial void LogSearchRun(string searchTerm, int resultCount);
}
