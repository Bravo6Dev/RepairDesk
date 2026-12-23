using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;

namespace RepairDesk.Tests.Unit;

public class ModelSnapshotTests
{
    [Fact]
    public void Model_HasNoPendingChangesComparedToTheMigrationSnapshot()
    {
        var options = new DbContextOptionsBuilder<RepairDbContext>().UseNpgsql("Host=localhost").Options;
        using var context = new RepairDbContext(options);

        Assert.False(
            context.Database.HasPendingModelChanges(),
            "The model differs from the migration snapshot. Add a migration (see README).");
    }
}
