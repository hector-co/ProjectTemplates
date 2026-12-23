using Microsoft.EntityFrameworkCore;

namespace Shared.Infrastructure.DataAccess;

public interface IModuleEntityConfiguration
{
    void Configure(ModelBuilder modelBuilder);
}
