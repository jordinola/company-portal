using CompanyPortal.Domain.Companies;

namespace CompanyPortal.Application.Companies;

public interface ICompanyRepository
{
    Task AddAsync(Company company, CancellationToken cancellationToken);

    Task<Company?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Returns the matching companies, newest first.</summary>
    Task<IReadOnlyList<Company>> ListAsync(CompanyFilter filter, CancellationToken cancellationToken);
}
