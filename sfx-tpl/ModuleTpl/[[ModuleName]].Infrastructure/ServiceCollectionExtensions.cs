using Microsoft.Extensions.DependencyInjection;

namespace [[ApplicationName]].[[ModuleName]].Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection Add[[ModuleName]]Infrastructure(this IServiceCollection services)
    {
        return services;
    }
}