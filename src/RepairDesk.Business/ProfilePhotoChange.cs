using SkiaSharp;

namespace RepairDesk.Business;

/// <summary>A pending replacement or removal. A null change retains the saved photo.</summary>
public sealed class ProfilePhotoChange
{
    private const int MaxFileBytes = 5 * 1024 * 1024;
    private const int MaxDimension = 4096;
    private const int PhotoSize = 256;
    private readonly byte[]? _photo;

    private ProfilePhotoChange(byte[]? photo) => _photo = photo;

    public static ProfilePhotoChange Remove { get; } = new(null);

    public byte[]? GetPhotoBytes() => _photo?.ToArray();

    public static ProfilePhotoChange FromImage(Stream source)
    {
        if (source.CanSeek && source.Length - source.Position > MaxFileBytes)
        {
            throw new BusinessRuleException(Messages.ProfilePhotoTooLarge);
        }

        var bytes = new byte[MaxFileBytes + 1];
        var length = source.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
        if (length > MaxFileBytes)
        {
            throw new BusinessRuleException(Messages.ProfilePhotoTooLarge);
        }

        ReadOnlySpan<byte> input = bytes.AsSpan(0, length);
        // Decoders can render complete scanlines from files missing their end marker.
        ReadOnlySpan<byte> jpegStart = [0xff, 0xd8, 0xff];
        ReadOnlySpan<byte> jpegEnd = [0xff, 0xd9];
        ReadOnlySpan<byte> pngStart = [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a];
        ReadOnlySpan<byte> pngEnd = [0, 0, 0, 0, 0x49, 0x45, 0x4e, 0x44, 0xae, 0x42, 0x60, 0x82];
        if (!(input.StartsWith(jpegStart) && input.EndsWith(jpegEnd)) &&
            !(input.StartsWith(pngStart) && input.EndsWith(pngEnd)))
        {
            throw new BusinessRuleException(Messages.InvalidProfilePhoto);
        }

        using var encoded = new MemoryStream(bytes, 0, length, writable: false);
        using var codec = SKCodec.Create(encoded);
        if (codec?.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
        {
            throw new BusinessRuleException(Messages.InvalidProfilePhoto);
        }

        var info = codec.Info;
        if (info.Width > MaxDimension || info.Height > MaxDimension)
        {
            throw new BusinessRuleException(Messages.ProfilePhotoDimensionsTooLarge);
        }

        var pixelInfo = new SKImageInfo(info.Width, info.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var bitmap = new SKBitmap(pixelInfo);
        if (codec.GetPixels(pixelInfo, bitmap.GetPixels(), bitmap.RowBytes, SKCodecOptions.Default) != SKCodecResult.Success)
        {
            throw new BusinessRuleException(Messages.InvalidProfilePhoto);
        }

        var side = Math.Min(info.Width, info.Height);
        var left = (info.Width - side) / 2f;
        var top = (info.Height - side) / 2f;
        var crop = new SKRect(left, top, left + side, top + side);
        using var square = SKSurface.Create(new SKImageInfo(PhotoSize, PhotoSize));
        square.Canvas.Clear(SKColors.Transparent);
        OrientPreview(square.Canvas, codec.EncodedOrigin);
        using var image = SKImage.FromBitmap(bitmap);
        square.Canvas.DrawImage(image, crop, SKRect.Create(PhotoSize, PhotoSize),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None));
        using var cropped = square.Snapshot();
        using var png = cropped.Encode(SKEncodedImageFormat.Png, 100);
        return new ProfilePhotoChange(png.ToArray());
    }

    private static void OrientPreview(SKCanvas canvas, SKEncodedOrigin origin)
    {
        const float center = PhotoSize / 2f;
        canvas.Translate(center, center);
        if (origin is SKEncodedOrigin.TopRight or SKEncodedOrigin.LeftTop)
            canvas.Scale(-1, 1);
        if (origin is SKEncodedOrigin.BottomLeft or SKEncodedOrigin.RightBottom)
            canvas.Scale(1, -1);

        canvas.RotateDegrees(origin switch
        {
            SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom => 90,
            SKEncodedOrigin.BottomRight => 180,
            SKEncodedOrigin.LeftBottom => -90,
            _ => 0,
        });
        canvas.Translate(-center, -center);
    }
}
