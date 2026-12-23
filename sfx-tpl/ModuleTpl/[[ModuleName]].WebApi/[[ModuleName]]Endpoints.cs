using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace [[ApplicationName]].[[ModuleName]].WebApi;

public static class [[ModuleName]]Endpoints
{
    public static void Map[[ModuleName]]Endpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/[[KebabCase(ModuleName)]]");
    }
}