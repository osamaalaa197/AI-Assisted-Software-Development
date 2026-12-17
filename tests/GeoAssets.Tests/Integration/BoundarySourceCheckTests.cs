using System.Text.Json;

namespace GeoAssets.Tests.Integration;

/// <summary>
/// TC-085 — boundary source check (ADR-008 v3.1 pass rule (a)–(d), task-specs T-02 Q7/Q9/Q11): the result of
/// scripts/data/check-boundary.py is recorded in boundary_source.notes, it is a PASS, and it was made on the
/// boundary file that is loaded. CI also re-runs the check itself (ci.yml, job boundary-check).
/// </summary>
[Collection(PostGisCollection.Name)]
public class BoundarySourceCheckTests(PostGisFixture db)
{
    [Fact]
    public async Task TC085_SourceCheck_PassIsRecordedInBoundarySourceNotes()
    {
        var connectionString = await db.StartedAppDatabaseAsync();

        var notes = await Db.ScalarAsync<string>(connectionString, "SELECT notes FROM boundary_source WHERE id = 1");

        Assert.StartsWith("TC-085 source check (ADR-008 v3.1): PASS", notes);
        Assert.DoesNotContain("\nFAIL ", notes);
        foreach (var rule in new[] { "(a) land border", "(b) maritime extent from Jeddah", "(b) maritime extent from Farasan",
                     "(c) Haql inside", "(c) Nuweiba (Egypt) outside", "(c) Manama outside", "(d) TC-038 Riyadh inside" })
        {
            Assert.Contains(rule, notes);
        }
    }

    [Fact]
    public async Task TC085_SourceCheck_RecordsEverySecondSourceExceptionWithItsControlPoints()
    {
        var connectionString = await db.StartedAppDatabaseAsync();
        using var exceptions = JsonDocument.Parse(File.ReadAllText(RepoFiles.PathOf("data/boundary/check-exceptions.json")));

        var notes = await Db.ScalarAsync<string>(connectionString, "SELECT notes FROM boundary_source WHERE id = 1");

        foreach (var e in exceptions.RootElement.GetProperty("exceptions").EnumerateArray())
        {
            Assert.Contains($"second-source difference recorded: {e.GetProperty("reason").GetString()}", notes);
        }
        foreach (var point in exceptions.RootElement.GetProperty("control_points").EnumerateArray())
        {
            Assert.Contains($"PASS ({point.GetProperty("rule").GetString()}) control point {point.GetProperty("iso").GetString()} " +
                            point.GetProperty("name").GetString(), notes);
        }
        Assert.Contains("NEW — for BO acceptance", notes); // Jordan and Iraq (D-44, Q77)
    }

    [Fact]
    public void TC085_SourceCheck_WasMadeOnTheBoundaryFileThatIsLoaded()
    {
        using var result = JsonDocument.Parse(File.ReadAllText(RepoFiles.PathOf("data/boundary/check-result.json")));

        Assert.Equal("PASS", result.RootElement.GetProperty("result").GetString());
        Assert.Equal(RepoFiles.Sha256("data/boundary/ksa-boundary.geojson"),
            result.RootElement.GetProperty("boundary_sha256").GetString());
    }
}
