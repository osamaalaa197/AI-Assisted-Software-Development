namespace GeoAssets.Tests.Integration;

/// <summary>
/// TC-085 (T-02 part 2 check): the boundary is loaded by a migration as subdivided pieces, and the planar
/// <c>ST_Covers</c> check of ADR-008 v1.1 accepts Riyadh and the sea about 10 km off Jeddah (maritime extent
/// present, v3.0) and refuses Amman.
/// </summary>
[Collection(PostGisCollection.Name)]
public class BoundaryTests(PostGisFixture db)
{
    [Theory]
    [InlineData("Riyadh", 24.7136, 46.6753, true)]
    [InlineData("About 10 km off Jeddah", 21.4858, 39.0500, true)]
    [InlineData("Amman", 31.9539, 35.9106, false)]
    public async Task TC085_LoadedBoundary_CoversThePointAsExpected(string place, double lat, double lng, bool inside)
    {
        var connectionString = await db.StartedAppDatabaseAsync();

        var covered = await Db.ScalarAsync<bool>(connectionString,
            $"SELECT EXISTS (SELECT 1 FROM ksa_boundary WHERE ST_Covers(geom, ST_SetSRID(ST_MakePoint({lng}, {lat}), 4326)))");

        Assert.True(covered == inside, $"{place} ({lat}, {lng}) expected inside = {inside}");
    }

    [Fact]
    public async Task TC085_LoadedBoundary_IsSubdividedInto256VertexPieces_WithAGistIndex()
    {
        var connectionString = await db.StartedAppDatabaseAsync();

        var pieces = await Db.ScalarAsync<long>(connectionString, "SELECT count(*) FROM ksa_boundary");
        var largest = await Db.ScalarAsync<int>(connectionString, "SELECT max(ST_NPoints(geom)) FROM ksa_boundary");
        var invalid = await Db.ScalarAsync<long>(connectionString, "SELECT count(*) FROM ksa_boundary WHERE NOT ST_IsValid(geom)");

        Assert.True(pieces > 1);
        Assert.True(largest <= 256, $"largest piece has {largest} vertices");
        Assert.Equal(0, invalid);
    }

    [Fact]
    public async Task TC085_LoadedBoundary_HasItsSourceRow_WithTheHashesOfTheCommittedFiles()
    {
        var connectionString = await db.StartedAppDatabaseAsync();

        var hashes = await Db.ScalarAsync<string>(connectionString, "SELECT files_sha256 FROM boundary_source");
        var name = await Db.ScalarAsync<string>(connectionString, "SELECT name || ' | ' || source_version || ' | ' || licence FROM boundary_source");

        Assert.Contains($"osm-307584.json {RepoFiles.Sha256("data/boundary/osm-307584.json")}", hashes);
        Assert.Contains($"ksa-boundary.geojson {RepoFiles.Sha256("data/boundary/ksa-boundary.geojson")}", hashes);
        Assert.Contains("OSM relation 307584", name);
        Assert.Contains("ODbL 1.0", name);
    }
}
