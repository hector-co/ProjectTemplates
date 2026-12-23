using Microsoft.Extensions.DependencyInjection;
using Shared.Application;
using Shared.Domain;
using Shared.Infrastructure.DataAccess;

namespace Shared.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSharedInfrastructure(this IServiceCollection services)
    {
        services.AddSharedApplication();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }
}
