using Microsoft.EntityFrameworkCore;

namespace RepairDesk.Tests.Integration;

public class MigrationTests
{
    [PostgresFact]
    public async Task Migrations_ApplyCleanlyToAnEmptyDatabase()
    {
        await using var database = await TestDatabase.CreateAsync(migrate: false);
        await using var context = database.CreateContext();

        await context.Database.MigrateAsync();

        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
        Assert.Equal(context.Database.GetMigrations(), await context.Database.GetAppliedMigrationsAsync());

        var tables = await context.Database
            .SqlQuery<string>($"SELECT tablename AS \"Value\" FROM pg_tables WHERE schemaname = 'public'")
            .ToListAsync();
        Assert.Contains("staff_accounts", tables);
        Assert.Contains("customers", tables);
        Assert.Contains("devices", tables);
        Assert.Contains("repair_orders", tables);

        var sequences = await context.Database
            .SqlQuery<string>($"SELECT sequencename AS \"Value\" FROM pg_sequences WHERE schemaname = 'public'")
            .ToListAsync();
        Assert.Contains("repair_number_seq", sequences);
        Assert.Contains("invoice_number_seq", sequences);
    }
}
