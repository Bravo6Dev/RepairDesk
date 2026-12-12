using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

/// <summary>Seeding helpers shared by integration tests.</summary>
internal static class TestData
{
    /// <summary>Inserts a staff account (history and approval rows reference one) and returns its id.</summary>
    public static async Task<int> SeedStaffAsync(RepairDbContext context, string username = "seed-staff")
    {
        var existing = context.StaffAccounts.Where(s => s.Username == username).Select(s => (int?)s.Id).FirstOrDefault();
        if (existing is { } id)
        {
            return id;
        }

        var staff = StaffAccount.Create(username, "secret1", DateTime.UtcNow);
        context.StaffAccounts.Add(staff);
        await context.SaveChangesAsync();
        return staff.Id;
    }
}
