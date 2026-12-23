using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.DataAccess;

namespace [[ApplicationName]].[[ModuleName]].Infrastructure.DataAccess;

public sealed class [[ModuleName]]EntityConfiguration : IModuleEntityConfiguration
{
    internal const string DbSchema = "[[CamelCase(ModuleName)]]";

    public void Configure(ModelBuilder modelBuilder)
    {
    }
}