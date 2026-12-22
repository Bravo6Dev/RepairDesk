using RepairDesk.Business;
using RepairDesk.Presentation.Controls;
using SkiaSharp;

namespace RepairDesk.Tests.Unit;

public class ProfileDraftTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Reapply_PreservesPendingNameOrPhoneAndPhotoWithoutRestoringUneditedValues(bool editPhone)
    {
        using var bitmap = new SKBitmap(8, 8);
        using var encoded = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = encoded.AsStream();
        var photo = editPhone ? ProfilePhotoChange.Remove : ProfilePhotoChange.FromImage(stream);

        var draft = ProfileDraft.Capture("سالم", "0910000001",
            editPhone ? "سالم" : "مسودة", editPhone ? "0930000003" : "0910000001", photo);

        var reapplied = draft.ApplyTo("اسم محفوظ حديثًا", "0920000002");

        Assert.Equal(editPhone ? "اسم محفوظ حديثًا" : "مسودة", reapplied.DisplayName);
        Assert.Equal(editPhone ? "0930000003" : "0920000002", reapplied.PhoneNumber);
        Assert.Same(photo, reapplied.PhotoChange);
    }
}
