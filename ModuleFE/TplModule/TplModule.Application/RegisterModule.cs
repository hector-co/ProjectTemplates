using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace TplNamespace.Application;

public static class RegisterModule
{
    public static void RegisterTplModule(this WebApplicationBuilder builder)
    {

        builder.Services.AddFastEndpoints(options => options.Assemblies =
        [
            Assembly.Load("TplNamespace.Application")
        ]);
    }
}
