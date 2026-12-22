using RepairDesk.Business;
using SkiaSharp;

namespace RepairDesk.Tests.Unit;

public class ProfilePhotoChangeTests
{
    [Theory]
    [InlineData(90, 30, SKEncodedImageFormat.Jpeg)]
    [InlineData(30, 90, SKEncodedImageFormat.Png)]
    public void FromImage_StoresTheCenterAsASquarePng(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.Blue);
        using var canvas = new SKCanvas(bitmap);
        using var paint = new SKPaint { Color = SKColors.Red };
        canvas.DrawRect((width - 30) / 2, (height - 30) / 2, 30, 30, paint);
        using var encoded = bitmap.Encode(format, 100);
        using var stream = encoded.AsStream();

        var change = ProfilePhotoChange.FromImage(stream);

        using var processed = SKBitmap.Decode(change.GetPhotoBytes());
        Assert.Equal(256, processed.Width);
        Assert.Equal(256, processed.Height);
        Assert.True(processed.GetPixel(24, 24).Red > 240);
        Assert.True(processed.GetPixel(231, 231).Red > 240);
        using var processedStream = new MemoryStream(change.GetPhotoBytes()!);
        using var codec = SKCodec.Create(processedStream);
        Assert.Equal(SKEncodedImageFormat.Png, codec.EncodedFormat);
    }

    [Fact]
    public void FromImage_AppliesJpegOrientationToThePreview()
    {
        using var bitmap = new SKBitmap(40, 60);
        bitmap.Erase(SKColors.Blue);
        using var canvas = new SKCanvas(bitmap);
        using var paint = new SKPaint { Color = SKColors.Red };
        canvas.DrawRect(0, 0, 40, 30, paint);
        using var encoded = bitmap.Encode(SKEncodedImageFormat.Jpeg, 100);
        var jpeg = encoded.ToArray();
        // An EXIF APP1 segment with orientation 6 (rotate clockwise 90 degrees).
        byte[] orientation = [
            0xff, 0xe1, 0, 34, 0x45, 0x78, 0x69, 0x66, 0, 0,
            0x49, 0x49, 42, 0, 8, 0, 0, 0, 1, 0,
            0x12, 1, 3, 0, 1, 0, 0, 0, 6, 0, 0, 0, 0, 0, 0, 0,
        ];
        using var stream = new MemoryStream([..jpeg[..2], ..orientation, ..jpeg[2..]]);

        using var processed = SKBitmap.Decode(ProfilePhotoChange.FromImage(stream).GetPhotoBytes());

        Assert.True(processed.GetPixel(32, 128).Blue > 240);
        Assert.True(processed.GetPixel(224, 128).Red > 240);
    }

    [Fact]
    public void FromImage_RejectsUnsupportedAndCorruptContent()
    {
        using var bitmap = new SKBitmap(40, 30);
        bitmap.Erase(SKColors.Red);
        using var png = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        using var webp = bitmap.Encode(SKEncodedImageFormat.Webp, 100);

        using var unsupported = webp.AsStream();
        using var corrupt = new MemoryStream(png.ToArray()[..(int)(png.Size / 2)]);
        using var truncated = new MemoryStream(png.ToArray()[..^12]);
        foreach (var stream in new[] { unsupported, corrupt, truncated })
        {
            var error = Assert.Throws<BusinessRuleException>(() => ProfilePhotoChange.FromImage(stream));
            Assert.Contains("اختر ملف JPEG أو PNG صالحًا.", error.Message);
        }
    }

    [Fact]
    public void FromImage_AcceptsACompleteJpegWithTrailingData()
    {
        using var bitmap = new SKBitmap(40, 30);
        using var encoded = bitmap.Encode(SKEncodedImageFormat.Jpeg, 100);
        using var stream = new MemoryStream([..encoded.ToArray(), 0, 0, 0, 24, 0x66, 0x74, 0x79, 0x70]);

        using var processed = SKBitmap.Decode(ProfilePhotoChange.FromImage(stream).GetPhotoBytes());

        Assert.Equal(256, processed.Width);
        Assert.Equal(256, processed.Height);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FromImage_RejectsTruncatedJpegEvenWithAnEndMarkerInMetadata(bool includeMetadata)
    {
        using var bitmap = new SKBitmap(40, 30);
        using var encoded = bitmap.Encode(SKEncodedImageFormat.Jpeg, 100);
        var jpeg = encoded.ToArray();
        // An APP segment may contain marker-like bytes, such as an embedded thumbnail's end marker.
        byte[] metadata = [0xff, 0xef, 0, 4, 0xff, 0xd9];
        using var stream = new MemoryStream(includeMetadata ? [..jpeg[..2], ..metadata, ..jpeg[2..^2]] : jpeg[..^2]);

        var error = Assert.Throws<BusinessRuleException>(() => ProfilePhotoChange.FromImage(stream));

        Assert.Contains("اختر ملف JPEG أو PNG صالحًا.", error.Message);
    }

    [Fact]
    public void FromImage_EnforcesByteAndDimensionLimits()
    {
        using var bitmap = new SKBitmap(4097, 1);
        bitmap.Erase(SKColors.Red);
        using var png = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        using var tooWide = png.AsStream();
        var dimensionsError = Assert.Throws<BusinessRuleException>(() => ProfilePhotoChange.FromImage(tooWide));
        Assert.Contains("٤٠٩٦ بكسل", dimensionsError.Message);

        using var smallBitmap = new SKBitmap(8, 8);
        smallBitmap.Erase(SKColors.Red);
        using var jpg = smallBitmap.Encode(SKEncodedImageFormat.Jpeg, 100);
        var original = jpg.ToArray();
        var padded = new byte[5 * 1024 * 1024];
        original.AsSpan(0, original.Length - 2).CopyTo(padded);
        // JPEG permits fill bytes before a marker. Pad before the end marker.
        padded.AsSpan(original.Length - 2).Fill(0xff);
        padded[^1] = 0xd9;
        using var atLimit = new MemoryStream(padded);
        Assert.NotEmpty(ProfilePhotoChange.FromImage(atLimit).GetPhotoBytes()!);

        Array.Resize(ref padded, padded.Length + 1);
        using var aboveLimit = new MemoryStream(padded);
        var sizeError = Assert.Throws<BusinessRuleException>(() => ProfilePhotoChange.FromImage(aboveLimit));
        Assert.Contains("٥ ميغابايت", sizeError.Message);
    }
}
