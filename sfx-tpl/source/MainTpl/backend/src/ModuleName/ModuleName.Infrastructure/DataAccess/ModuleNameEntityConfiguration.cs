using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.DataAccess;

namespace ApplicationName.ModuleName.Infrastructure.DataAccess;

public sealed class ModuleNameEntityConfiguration : IModuleEntityConfiguration
{
    internal const string DbSchema = "moduleName";

    public void Configure(ModelBuilder modelBuilder)
    {
    }
}