using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shared.Application;

namespace TplNamespace.Infrastructure;

public static class Configurations
{
    public const string DbSchema = "tplDbSchema";

    public static void ApplyTplModuleConfigurations(this ModelBuilder modelBuilder)
    {
    }

    public static async Task ApplyTplModuleSeedData(this IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        var context = serviceProvider.GetRequiredService<IDbContext>();
        var env = serviceProvider.GetRequiredService<IHostEnvironment>();
    }
}
