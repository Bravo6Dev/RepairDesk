using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

internal static class TestData
{
    public static async Task<int> SeedStaffAsync(RepairDbContext context, string displayName = "seed-staff")
    {
        const string phoneNumber = "0910000001";
        var existing = context.StaffAccounts.Where(s => s.PhoneNumber == phoneNumber).Select(s => (int?)s.Id).FirstOrDefault();
        if (existing is { } id)
        {
            return id;
        }

        var staff = StaffAccount.Create(displayName, phoneNumber, "secret1", DateTime.UtcNow);
        context.StaffAccounts.Add(staff);
        await context.SaveChangesAsync();
        return staff.Id;
    }
}
