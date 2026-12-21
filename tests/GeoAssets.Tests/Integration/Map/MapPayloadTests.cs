using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Text;
using GeoAssets.Api.Data;
using GeoAssets.Tests.Integration.Auth;
using Microsoft.EntityFrameworkCore;
using Xunit.Abstractions;
using static GeoAssets.Tests.Integration.Assets.AssetHost;

namespace GeoAssets.Tests.Integration.Map;

/// <summary>
/// TC-084 (task-specs T-13 part 3, Q5): 10,000 seeded assets on <c>GET /api/assets/points</c> answer in ≤ 300 KB
/// compressed (Brotli and gzip) and ≤ 1 s. The measured numbers are printed to the test output (TRX) for the
/// Phase 05 test record.
/// </summary>
[Collection(PostGisCollection.Name)]
public class MapPayloadTests(PostGisFixture db, ITestOutputHelper output)
{
    private const int SeedCount = 10_000;
    private const int MaxCompressedBytes = 300 * 1024;
    private const long MaxElapsedMs = 1_000;

    [Fact]
    public async Task TC084_PointsForTenThousandSeedAssets_Are300KbAndOneSecondOrLess_WithBrotliAndGzip()
    {
        var connectionString = await db.CreateEmptyDatabaseAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>();
        AppDbContext.Configure(options, connectionString);
        await using (var context = new AppDbContext(options.Options))
        {
            var seeded = await DemoSeed.RunAsync(context, SeedCount);
            Assert.Equal(SeedCount, seeded.Created);
            Assert.Equal(SeedCount, seeded.TotalActive);
        }

        using var host = AuthHost.StartAt(connectionString);
        using var admin = await SignedInAsync(host);

        foreach (var encoding in new[] { "br", "gzip" })
        {
            // One warm-up request per encoding (JIT, EF query plan); only the second request is measured.
            var warmUp = await GetPointsAsync(admin, encoding);
            Assert.Equal(HttpStatusCode.OK, warmUp.Status);
            var measured = await GetPointsAsync(admin, encoding);

            output.WriteLine(
                $"TC-084 {encoding}: {measured.Bytes} compressed bytes ({measured.Bytes / 1024.0:F1} KB), " +
                $"{measured.ElapsedMs} ms, {measured.Points} points, HTTP {(int)measured.Status}");

            Assert.Equal(HttpStatusCode.OK, measured.Status);
            Assert.Equal(encoding, measured.ContentEncoding);
            Assert.Equal(SeedCount, measured.Points);
            Assert.True(measured.Bytes <= MaxCompressedBytes,
                $"{encoding}: {measured.Bytes} compressed bytes exceeds the {MaxCompressedBytes}-byte (300 KB) budget.");
            Assert.True(measured.ElapsedMs <= MaxElapsedMs,
                $"{encoding}: {measured.ElapsedMs} ms exceeds the {MaxElapsedMs} ms budget.");
        }
    }

    private static async Task<(HttpStatusCode Status, string ContentEncoding, int Bytes, long ElapsedMs, int Points)>
        GetPointsAsync(TestBrowser browser, string acceptEncoding)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/assets/points");
        request.Headers.TryAddWithoutValidation("Accept-Encoding", acceptEncoding);
        var watch = Stopwatch.StartNew();
        using var response = await browser.SendAsync(request);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        watch.Stop();

        var encoding = string.Join(",", response.Content.Headers.ContentEncoding);
        var points = response.StatusCode == HttpStatusCode.OK && encoding == acceptEncoding
            ? MapHost.Parse(Decompress(bytes, encoding)).Count
            : 0;
        return (response.StatusCode, encoding, bytes.Length, watch.ElapsedMilliseconds, points);
    }

    private static string Decompress(byte[] bytes, string encoding)
    {
        using var input = new MemoryStream(bytes);
        using Stream stream = encoding == "br"
            ? new BrotliStream(input, CompressionMode.Decompress)
            : new GZipStream(input, CompressionMode.Decompress);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
