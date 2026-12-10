using CompanyPortal.Application.Companies;
using CompanyPortal.Infrastructure.Companies;
using Microsoft.Extensions.DependencyInjection;

namespace CompanyPortal.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services) =>
        services.AddSingleton<ICompanyRepository, InMemoryCompanyRepository>();
}
