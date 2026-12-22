using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>The signed-in staff member's profile and its optimistic concurrency version.</summary>
public sealed record StaffProfile(StaffSession Session, string PhoneNumber, DateTime CreatedAt, uint Version)
{
    public byte[]? Photo { get; init; }

    public bool RequiresCurrentPassword(string? phoneNumber) =>
        StaffAccount.NormalizePhoneNumber(phoneNumber) is { } normalized && normalized != PhoneNumber;
}
