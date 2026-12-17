using GeoAssets.Api.Features.Assets.Rules;
using GeoAssets.Api.Shared;
using SkiaSharp;

namespace GeoAssets.Api.Features.Assets;

public sealed record ProcessedPhoto(byte[] Original, byte[] Thumbnail, string Extension);

public sealed record PhotoProcessingResult(ProcessedPhoto? Photo, string? ErrorCode);

/// <summary>
/// Decodes an uploaded photo with SkiaSharp, refuses anything that is not a decodable JPEG/PNG or exceeds the
/// ADR-010 limits, honours the EXIF orientation, then re-encodes the original (JPEG q85 / PNG) and a 320 px
/// thumbnail from the pixels only, so every EXIF/GPS/device/timestamp block and any trailing payload is gone
/// (ADR-010 v1.1, TC-029, TC-030, TC-075).
/// </summary>
public static class PhotoProcessor
{
    public static PhotoProcessingResult Process(byte[] bytes)
    {
        if (bytes.Length > PhotoRules.MaxBytes) return new PhotoProcessingResult(null, ErrorCodes.PhotoSize);

        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            using var codec = SKCodec.Create(stream);
            if (codec is null) return new PhotoProcessingResult(null, ErrorCodes.PhotoType);

            var format = codec.EncodedFormat;
            if (format is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
                return new PhotoProcessingResult(null, ErrorCodes.PhotoType);

            var info = codec.Info;
            if (info.Width <= 0 || info.Height <= 0) return new PhotoProcessingResult(null, ErrorCodes.PhotoType);
            if (info.Width > PhotoRules.MaxSide || info.Height > PhotoRules.MaxSide ||
                (long)info.Width * info.Height > PhotoRules.MaxPixels)
                return new PhotoProcessingResult(null, ErrorCodes.PhotoDimensions);

            using var decoded = new SKBitmap(info);
            if (codec.GetPixels(decoded.Info, decoded.GetPixels()) != SKCodecResult.Success)
                return new PhotoProcessingResult(null, ErrorCodes.PhotoType);

            var png = format == SKEncodedImageFormat.Png;
            var oriented = ApplyOrientation(decoded, codec.EncodedOrigin);
            try
            {
                var pixels = oriented ?? decoded;
                var original = Encode(pixels, png);
                var thumbnail = EncodeThumbnail(pixels, png);
                return new PhotoProcessingResult(
                    new ProcessedPhoto(original, thumbnail, png ? ".png" : ".jpg"), null);
            }
            finally
            {
                oriented?.Dispose();
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException and not OperationCanceledException)
        {
            // Corrupt or undecodable bytes are a PHOTO_TYPE refusal, never an unhandled 500.
            return new PhotoProcessingResult(null, ErrorCodes.PhotoType);
        }
    }

    /// <summary>
    /// Rotates/mirrors the decoded pixels according to the EXIF orientation (values 2-8) so the stored image is
    /// upright without keeping any EXIF block. Returns null when no geometry change is needed (orientation 1).
    /// </summary>
    private static SKBitmap? ApplyOrientation(SKBitmap source, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default) return null;

        var w = source.Width;
        var h = source.Height;
        var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var targetWidth = swap ? h : w;
        var targetHeight = swap ? w : h;
        var target = new SKBitmap(new SKImageInfo(targetWidth, targetHeight, source.ColorType, source.AlphaType));
        try
        {
            float[] m = origin switch
            {
                SKEncodedOrigin.TopRight => [-1, 0, w, 0, 1, 0, 0, 0, 1],
                SKEncodedOrigin.BottomRight => [-1, 0, w, 0, -1, h, 0, 0, 1],
                SKEncodedOrigin.BottomLeft => [1, 0, 0, 0, -1, h, 0, 0, 1],
                SKEncodedOrigin.LeftTop => [0, 1, 0, 1, 0, 0, 0, 0, 1],
                SKEncodedOrigin.RightTop => [0, -1, h, 1, 0, 0, 0, 0, 1],
                SKEncodedOrigin.RightBottom => [0, -1, h, -1, 0, w, 0, 0, 1],
                SKEncodedOrigin.LeftBottom => [0, 1, 0, -1, 0, w, 0, 0, 1],
                _ => [1, 0, 0, 0, 1, 0, 0, 0, 1],
            };
            using var canvas = new SKCanvas(target);
            canvas.SetMatrix(new SKMatrix(m[0], m[1], m[2], m[3], m[4], m[5], m[6], m[7], m[8]));
            canvas.DrawBitmap(source, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest), null);
            canvas.Flush();
            return target;
        }
        catch
        {
            target.Dispose();
            throw;
        }
    }

    private static byte[] EncodeThumbnail(SKBitmap source, bool png)
    {
        var longSide = Math.Max(source.Width, source.Height);
        if (longSide <= PhotoRules.ThumbnailLongSide) return Encode(source, png);

        var scale = (double)PhotoRules.ThumbnailLongSide / longSide;
        var width = Math.Max(1, (int)Math.Round(source.Width * scale));
        var height = Math.Max(1, (int)Math.Round(source.Height * scale));
        using var target = new SKBitmap(new SKImageInfo(width, height, source.ColorType, source.AlphaType));
        using (var canvas = new SKCanvas(target))
        {
            canvas.Clear(SKColors.Transparent);
            canvas.Scale((float)width / source.Width, (float)height / source.Height);
            canvas.DrawBitmap(source, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None), null);
            canvas.Flush();
        }
        return Encode(target, png);
    }

    private static byte[] Encode(SKBitmap bitmap, bool png)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(png ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg,
            png ? 100 : PhotoRules.JpegQuality);
        return data?.ToArray() ?? throw new InvalidOperationException("SkiaSharp returned no encoded image data.");
    }
}
