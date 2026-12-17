using System.Text;
using SkiaSharp;

namespace GeoAssets.Tests.Integration.Assets;

/// <summary>Image fixtures for the photo tests (TC-029, TC-030, TC-034, TC-075): real JPEG/PNG bytes, EXIF metadata and oversized headers.</summary>
public static class PhotoFixtures
{
    public static byte[] Jpeg(int width = 640, int height = 480, bool quadrants = false) =>
        Encode(width, height, SKEncodedImageFormat.Jpeg, 90, quadrants);

    public static byte[] Png(int width = 640, int height = 480, bool quadrants = false) =>
        Encode(width, height, SKEncodedImageFormat.Png, 100, quadrants);

    /// <summary>Appends zero bytes after a valid image (a trailer, like a polyglot payload).</summary>
    public static byte[] PadTo(byte[] image, int length)
    {
        Assert.True(image.Length <= length, "The base image is already larger than the requested size.");
        var padded = new byte[length];
        image.CopyTo(padded, 0);
        return padded;
    }

    /// <summary>A PNG whose IHDR claims huge dimensions, refused from the header before any pixels are decoded.</summary>
    public static byte[] PngWithDimensions(int width, int height)
    {
        var png = Png(1, 1);
        WriteU32BigEndian(png, 16, (uint)width);
        WriteU32BigEndian(png, 20, (uint)height);
        var crc = Crc32(png, 12, 17);
        WriteU32BigEndian(png, 29, crc);
        return png;
    }

    /// <summary>
    /// Inserts an APP1 EXIF block right after SOI with orientation, make/model, timestamps and GPS coordinates.
    /// The pixels stay a normal SkiaSharp JPEG so the codec can honour the orientation (TC-075).
    /// </summary>
    public static byte[] JpegWithExif(byte[] jpeg, ushort orientation = 6)
    {
        Assert.True(jpeg.Length > 2 && jpeg[0] == 0xFF && jpeg[1] == 0xD8, "The base fixture must be a JPEG.");
        var tiff = BuildExifTiff(orientation);
        using var result = new MemoryStream();
        result.WriteByte(0xFF);
        result.WriteByte(0xD8);
        result.WriteByte(0xFF);
        result.WriteByte(0xE1);
        var length = 2 + 6 + tiff.Length;
        result.WriteByte((byte)(length >> 8));
        result.WriteByte((byte)length);
        result.Write(Encoding.ASCII.GetBytes("Exif\0\0"));
        result.Write(tiff);
        result.Write(jpeg, 2, jpeg.Length - 2);
        return result.ToArray();
    }

    public static bool ContainsAscii(byte[] bytes, string text) =>
        bytes.AsSpan().IndexOf(Encoding.ASCII.GetBytes(text)) >= 0;

    private static byte[] Encode(int width, int height, SKEncodedImageFormat format, int quality, bool quadrants)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque));
        using (var canvas = new SKCanvas(bitmap))
        {
            if (quadrants)
            {
                using var paint = new SKPaint();
                var midX = width / 2;
                var midY = height / 2;
                paint.Color = new SKColor(220, 30, 30);
                canvas.DrawRect(new SKRect(0, 0, midX, midY), paint);
                paint.Color = new SKColor(30, 180, 30);
                canvas.DrawRect(new SKRect(midX, 0, width, midY), paint);
                paint.Color = new SKColor(30, 60, 220);
                canvas.DrawRect(new SKRect(0, midY, midX, height), paint);
                paint.Color = new SKColor(230, 200, 30);
                canvas.DrawRect(new SKRect(midX, midY, width, height), paint);
            }
            else
            {
                canvas.Clear(new SKColor(40, 120, 200));
            }
        }
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, quality);
        return data.ToArray();
    }

    private static byte[] BuildExifTiff(ushort orientation)
    {
        using var stream = new MemoryStream(512);
        using var writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true);

        // TIFF header (little endian) and IFD0 with six entries in ascending tag order.
        writer.Write((byte)'I');
        writer.Write((byte)'I');
        writer.Write((ushort)42);
        writer.Write((uint)8);

        const int ifd0 = 8;
        const int entriesStart = ifd0 + 2;
        var makeValuePos = entriesStart + 0 * 12 + 8;
        var modelValuePos = entriesStart + 1 * 12 + 8;
        var dateValuePos = entriesStart + 3 * 12 + 8;
        var exifPointerPos = entriesStart + 4 * 12 + 8;
        var gpsPointerPos = entriesStart + 5 * 12 + 8;

        writer.Write((ushort)6);
        WriteEntry(writer, 0x010F, 2, 7, 0); // Make
        WriteEntry(writer, 0x0110, 2, 11, 0); // Model
        WriteEntry(writer, 0x0112, 3, 1, orientation); // Orientation (SHORT inline)
        WriteEntry(writer, 0x0132, 2, 20, 0); // DateTime
        WriteEntry(writer, 0x8769, 4, 1, 0); // ExifIFDPointer
        WriteEntry(writer, 0x8825, 4, 1, 0); // GPSInfoIFDPointer
        writer.Write((uint)0);

        var makeOffset = (uint)stream.Position;
        writer.Write(Encoding.ASCII.GetBytes("GeoCam\0"));
        if (stream.Position % 2 != 0) writer.Write((byte)0);

        var modelOffset = (uint)stream.Position;
        writer.Write(Encoding.ASCII.GetBytes("GeoPhone 1\0"));
        if (stream.Position % 2 != 0) writer.Write((byte)0);

        var dateOffset = (uint)stream.Position;
        writer.Write(Encoding.ASCII.GetBytes("2025:01:02 03:04:05\0"));
        while (stream.Position % 4 != 0) writer.Write((byte)0);

        // Exif IFD: DateTimeOriginal points at a second timestamp string.
        var exifIfdOffset = (uint)stream.Position;
        writer.Write((ushort)1);
        var exifDateValuePos = stream.Position + 8;
        WriteEntry(writer, 0x9003, 2, 20, 0);
        writer.Write((uint)0);
        var exifDateOffset = (uint)stream.Position;
        writer.Write(Encoding.ASCII.GetBytes("2025:01:02 03:04:05\0"));
        while (stream.Position % 4 != 0) writer.Write((byte)0);

        // GPS IFD: N 24.7136, E 46.6753 with rational coordinates.
        var gpsIfdOffset = (uint)stream.Position;
        writer.Write((ushort)5);
        writer.Write((ushort)0x0000);
        writer.Write((ushort)1); // BYTE
        writer.Write((uint)4);
        writer.Write((uint)0x00000302); // 2, 3, 0, 0
        writer.Write((ushort)0x0001);
        writer.Write((ushort)2); // ASCII
        writer.Write((uint)2);
        writer.Write((uint)0x0000004E); // "N\0"
        var gpsLatitudePos = stream.Position + 8;
        WriteEntry(writer, 0x0002, 5, 3, 0); // RATIONAL x3
        writer.Write((ushort)0x0003);
        writer.Write((ushort)2);
        writer.Write((uint)2);
        writer.Write((uint)0x00000045); // "E\0"
        var gpsLongitudePos = stream.Position + 8;
        WriteEntry(writer, 0x0004, 5, 3, 0); // RATIONAL x3
        writer.Write((uint)0);

        var latitudeOffset = (uint)stream.Position;
        WriteRational(writer, 24, 1);
        WriteRational(writer, 42, 1);
        WriteRational(writer, 4896, 100);
        var longitudeOffset = (uint)stream.Position;
        WriteRational(writer, 46, 1);
        WriteRational(writer, 40, 1);
        WriteRational(writer, 3108, 100);

        PatchU32(stream, makeValuePos, makeOffset);
        PatchU32(stream, modelValuePos, modelOffset);
        PatchU32(stream, dateValuePos, dateOffset);
        PatchU32(stream, exifPointerPos, exifIfdOffset);
        PatchU32(stream, gpsPointerPos, gpsIfdOffset);
        PatchU32(stream, (int)exifDateValuePos, exifDateOffset);
        PatchU32(stream, (int)gpsLatitudePos, latitudeOffset);
        PatchU32(stream, (int)gpsLongitudePos, longitudeOffset);

        writer.Flush();
        return stream.ToArray();
    }

    private static void WriteEntry(BinaryWriter writer, ushort tag, ushort type, uint count, uint value)
    {
        writer.Write(tag);
        writer.Write(type);
        writer.Write(count);
        writer.Write(value);
    }

    private static void WriteRational(BinaryWriter writer, uint numerator, uint denominator)
    {
        writer.Write(numerator);
        writer.Write(denominator);
    }

    private static void PatchU32(MemoryStream stream, int position, uint value)
    {
        var end = stream.Position;
        stream.Position = position;
        stream.Write(BitConverter.GetBytes(value));
        stream.Position = end;
    }

    private static void WriteU32BigEndian(byte[] bytes, int offset, uint value)
    {
        bytes[offset] = (byte)(value >> 24);
        bytes[offset + 1] = (byte)(value >> 16);
        bytes[offset + 2] = (byte)(value >> 8);
        bytes[offset + 3] = (byte)value;
    }

    private static uint Crc32(byte[] bytes, int offset, int count)
    {
        var crc = 0xFFFFFFFFu;
        for (var i = 0; i < count; i++)
        {
            crc ^= bytes[offset + i];
            for (var bit = 0; bit < 8; bit++)
                crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
        }
        return crc ^ 0xFFFFFFFFu;
    }
}
