using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;

namespace RepairDesk.Tests.Unit;

public class ModelSnapshotTests
{
    [Fact]
    public void Model_HasNoPendingChangesComparedToTheMigrationSnapshot()
    {
        // Compares the model with the snapshot in memory; no database connection is opened.
        var options = new DbContextOptionsBuilder<RepairDbContext>().UseNpgsql("Host=localhost").Options;
        using var context = new RepairDbContext(options);

        Assert.False(
            context.Database.HasPendingModelChanges(),
            "The model differs from the migration snapshot. Add a migration (see README).");
    }
}
