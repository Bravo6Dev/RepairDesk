using RepairDesk.Business;

namespace RepairDesk.Presentation.Controls;

internal sealed record ProfileDraft(string? DisplayName, string? PhoneNumber, ProfilePhotoChange? PhotoChange)
{
    public static ProfileDraft Capture(string savedName, string savedPhone, string name, string phone,
        ProfilePhotoChange? photoChange) => new(
        name == savedName ? null : name, phone == savedPhone ? null : phone, photoChange);

    public (string DisplayName, string PhoneNumber, ProfilePhotoChange? PhotoChange) ApplyTo(
        string latestName, string latestPhone) => (DisplayName ?? latestName, PhoneNumber ?? latestPhone, PhotoChange);
}
