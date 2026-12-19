using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

public class MigrationTests
{
    [PostgresFact]
    public async Task StaffProfilePhoto_MigratesExistingAccountsWithNoPhoto()
    {
        const string previousMigration = "20261219134510_StaffPhoneSignIn";
        await using var database = await TestDatabase.CreateAsync(migrate: false);
        await using var context = database.CreateContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(previousMigration);

        const string password = "test-password";
        var legacy = StaffAccount.Create("سالم", "0910000001", password, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
        await context.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO staff_accounts (phone_number, display_name, password_hash, password_salt, iterations, created_at)
            VALUES ({legacy.PhoneNumber}, {legacy.DisplayName}, {legacy.PasswordHash}, {legacy.PasswordSalt}, {legacy.Iterations}, {legacy.CreatedAt})
            """);

        await migrator.MigrateAsync();
        await migrator.MigrateAsync(previousMigration);
        await migrator.MigrateAsync();

        var auth = new AuthService(database.CreateContextFactory(), TimeProvider.System);
        var profile = await auth.GetProfileAsync(await auth.LoginAsync(legacy.PhoneNumber, password));
        Assert.Equal(legacy.DisplayName, profile.Session.DisplayName);
        Assert.Equal(legacy.PhoneNumber, profile.PhoneNumber);
        Assert.Equal(legacy.CreatedAt, profile.CreatedAt);
        Assert.Null(profile.Photo);
    }

    [PostgresFact]
    public async Task StaffPhoneSignIn_ClearsLegacyAccountsAndAllowsFreshSetup()
    {
        await using var database = await TestDatabase.CreateAsync(migrate: false);
        await using var context = database.CreateContext();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync("20261212095408_Billing");
        await context.Database.ExecuteSqlRawAsync("""
            INSERT INTO staff_accounts (username, password_hash, password_salt, iterations, created_at)
            VALUES ('legacy', decode('00', 'hex'), decode('00', 'hex'), 1, now())
            """);

        await migrator.MigrateAsync();
        Assert.Empty(await context.StaffAccounts.ToListAsync());

        var auth = new RepairDesk.Business.AuthService(database.CreateContextFactory(), TimeProvider.System);
        var first = await auth.CreateFirstAccountAsync("New Staff", "0940000001", "test-password", "test-password");
        var signedIn = await auth.LoginAsync("٠٩٤٠٠٠٠٠٠١", "test-password");
        Assert.Equal(first, signedIn);
    }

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
