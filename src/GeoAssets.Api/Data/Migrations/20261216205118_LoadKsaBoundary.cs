using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GeoAssets.Api.Data.Migrations
{
    /// <summary>
    /// Loads the Kingdom's boundary from the pinned files (ADR-008 v3.1, task-specs T-02 Q5): the source row with
    /// the SHA-256 of each file and the TC-085 result, and the polygon as ST_Subdivide pieces of at most 256 vertices.
    /// A GASGI file replaces it with one new migration.
    /// </summary>
    public partial class LoadKsaBoundary : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var source = BoundaryFiles.Source();
            migrationBuilder.Sql($"""
                INSERT INTO boundary_source (id, name, source_version, extracted_at, licence, files_sha256, notes, loaded_at)
                VALUES (1, {Text(source.Name)}, {Text(source.SourceVersion)},
                        {Text(source.ExtractedAt.ToUniversalTime().ToString("O"))}::timestamptz,
                        {Text(source.Licence)}, {Text(source.FilesSha256)}, {Text(source.Notes)}, now());
                """);
            migrationBuilder.Sql($"""
                INSERT INTO ksa_boundary (geom)
                SELECT ST_Multi(piece)
                FROM ST_Subdivide(ST_SetSRID(ST_GeomFromGeoJSON({Text(BoundaryFiles.GeometryJson())}), 4326), 256) AS piece;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM ksa_boundary; DELETE FROM boundary_source WHERE id = 1;");
        }

        /// <summary>A dollar-quoted SQL literal; the files never contain the tag.</summary>
        private static string Text(string value)
        {
            const string tag = "$geoassets$";
            if (value.Contains(tag, StringComparison.Ordinal)) throw new InvalidOperationException("Unexpected quote tag in boundary file.");
            return tag + value + tag;
        }
    }
}
