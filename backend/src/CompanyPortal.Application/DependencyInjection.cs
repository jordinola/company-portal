using CompanyPortal.Application.Companies;
using CompanyPortal.Domain.Companies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CompanyPortal.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<INameRelevancePolicy, DomainNameRelevancePolicy>();
        services.AddScoped<ICompanyService, CompanyService>();
        return services;
    }
}
