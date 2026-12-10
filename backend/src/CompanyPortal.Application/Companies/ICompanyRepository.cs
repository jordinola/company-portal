using CompanyPortal.Domain.Companies;

namespace CompanyPortal.Application.Companies;

public interface ICompanyRepository
{
    Task AddAsync(Company company, CancellationToken cancellationToken);

    Task<Company?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Returns false if there is no company with that id.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Returns one page of the matching companies, in the given order.</summary>
    Task<CompanyPage> ListPageAsync(
        CompanyFilter filter, CompanySort sort, int page, int pageSize, CancellationToken cancellationToken);

    /// <summary>Returns all matching companies, newest first.</summary>
    Task<IReadOnlyList<Company>> ListAsync(CompanyFilter filter, CancellationToken cancellationToken);
}
