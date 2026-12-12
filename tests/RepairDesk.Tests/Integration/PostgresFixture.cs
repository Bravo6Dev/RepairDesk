namespace RepairDesk.Tests.Integration;

/// <summary>One migrated database shared by the integration tests of a run; dropped afterwards.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public TestDatabase? Database { get; private set; }

    public async Task InitializeAsync()
    {
        if (TestDatabase.ServerConnectionString is not null)
        {
            Database = await TestDatabase.CreateAsync(migrate: true);
        }
    }

    public async Task DisposeAsync()
    {
        if (Database is not null)
        {
            await Database.DisposeAsync();
        }
    }

    public TestDatabase RequireDatabase() =>
        Database ?? throw new InvalidOperationException("Test database was not created.");

    public Task ResetAsync() => RequireDatabase().ExecuteAsync("TRUNCATE TABLE payments, invoice_lines, invoices, stock_movements, repair_parts, spare_parts, repair_status_history, repair_approvals, repair_orders, technicians, devices, customers, staff_accounts RESTART IDENTITY");
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}
