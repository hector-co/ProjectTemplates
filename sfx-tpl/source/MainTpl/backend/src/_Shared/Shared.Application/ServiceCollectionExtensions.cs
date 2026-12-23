using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Shared.Application.Auth;

namespace Shared.Application;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSharedApplication(this IServiceCollection services)
    {
        // Scoped, not singleton: it depends on IValidator<T> instances, which FluentValidation
        // registers as scoped, and Mediator itself is configured as ServiceLifetime.Scoped.
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        return services;
    }
}
