using System.Collections.Concurrent;
using CompanyPortal.Application.Companies;
using CompanyPortal.Domain.Companies;
using CompanyPortal.Domain.Text;

namespace CompanyPortal.Infrastructure.Companies;

internal sealed class InMemoryCompanyRepository : ICompanyRepository
{
    private readonly ConcurrentDictionary<Guid, Company> _companies = new();

    public Task AddAsync(Company company, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_companies.TryAdd(company.Id, company))
        {
            throw new InvalidOperationException($"Company {company.Id} already exists.");
        }

        return Task.CompletedTask;
    }

    public Task<Company?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(_companies.GetValueOrDefault(id));
    }

    public Task<IReadOnlyList<Company>> ListAsync(CompanyFilter filter, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<Company> matches = _companies.Values
            .Where(company => Matches(company.Name, filter.Name))
            .Where(company => Matches(company.Website.Domain, filter.Domain))
            .OrderByDescending(company => company.CreatedAt)
            .ThenByDescending(company => company.Id)
            .ToList();

        return Task.FromResult(matches);
    }

    // Ignores case and accents, so "nestle" finds "Nestlé".
    private static bool Matches(string value, string? term) =>
        term is null
        || TextNormalizer.RemoveAccents(value)
            .Contains(TextNormalizer.RemoveAccents(term), StringComparison.OrdinalIgnoreCase);
}
