using RepairDesk.Tests.Integration;

namespace RepairDesk.Tests.Unit;

public class TestDatabaseGuardTests
{
    private const string App = "Host=127.0.0.1;Port=5436;Database=repairdesk;Username=repairdesk;Password=x";

    [Fact]
    public void Refuses_WhenTestConnectionNamesTheApplicationDatabase()
    {
        var test = "Host=127.0.0.1;Port=5436;Database=RepairDesk;Username=repairdesk;Password=x";

        Assert.Throws<InvalidOperationException>(() => TestDatabase.EnsureNotApplicationDatabase(test, App));
    }

    [Fact]
    public void Refuses_WhenTestConnectionOmitsTheDatabaseAndDefaultsToTheApplicationOne()
    {
        // Npgsql defaults the database to the user name: user 'repairdesk' -> database 'repairdesk'.
        var test = "Host=127.0.0.1;Port=5436;Username=repairdesk;Password=x";

        Assert.Throws<InvalidOperationException>(() => TestDatabase.EnsureNotApplicationDatabase(test, App));
    }

    [Fact]
    public void Allows_ADifferentDatabase_OrNoConfiguredApplicationConnection()
    {
        var test = "Host=127.0.0.1;Port=5436;Database=postgres;Username=repairdesk;Password=x";

        TestDatabase.EnsureNotApplicationDatabase(test, App);
        TestDatabase.EnsureNotApplicationDatabase(test, null);
    }
}
