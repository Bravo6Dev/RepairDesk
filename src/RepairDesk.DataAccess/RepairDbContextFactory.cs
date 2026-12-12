using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RepairDesk.DataAccess;

/// <summary>Design-time factory used by <c>dotnet ef</c>.</summary>
public class RepairDbContextFactory : IDesignTimeDbContextFactory<RepairDbContext>
{
    public RepairDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<RepairDbContext>()
            .UseNpgsql(DatabaseConnection.Resolve())
            .Options;
        return new RepairDbContext(options);
    }
}
