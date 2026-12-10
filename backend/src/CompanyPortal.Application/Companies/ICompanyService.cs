using CompanyPortal.Application.Common;

namespace CompanyPortal.Application.Companies;

public interface ICompanyService
{
    Task<Result<CompanyResponse>> CreateAsync(CreateCompanyRequest request, CancellationToken cancellationToken);

    Task<CompanyResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Returns false if there is no company with that id.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<CompanyListResponse> ListAsync(CompanyQuery query, CancellationToken cancellationToken);
}
