using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Shared.Application.Auth;

public static class ApplicationBuilderExtensions
{
    public static IServiceCollection AddSessionInfo(this IServiceCollection services)
    {
        services.TryAddScoped<SessionInfo>();
        services.TryAddScoped<ISessionInfo>(provider => provider.GetRequiredService<SessionInfo>());
        return services;
    }

    public static IApplicationBuilder UseSessionInfo(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            if (context.User.Identity?.IsAuthenticated is true)
            {
                var sessionInfo = context.RequestServices.GetRequiredService<SessionInfo>();
                await sessionInfo.SetData(context);
            }
            await next(context);
        });
    }
}
