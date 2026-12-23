using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace ApplicationName.ModuleName.WebApi;

public static class ModuleNameEndpoints
{
    public static void MapModuleNameEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/module-name");
    }
}