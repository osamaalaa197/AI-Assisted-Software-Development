using GeoAssets.Api.Shared;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GeoAssets.Api.Data.Migrations
{
    /// <summary>
    /// Task-specs T-06 (Q8): installations seeded before T-06 stored <c>name_ar_norm = name_ar</c>; recompute it for
    /// the three seed rows with <see cref="ArabicText"/>, the one normaliser (no SQL copy of the rules). Rows are
    /// matched on <c>name_ar</c>; a fresh database has none yet and is seeded already normalised.
    /// </summary>
    public partial class RecomputeCategoryNameArNorm : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var (ar, _) in Seed.Categories)
            {
                migrationBuilder.UpdateData("categories", "name_ar", ar, "name_ar_norm", ArabicText.Normalise(ar));
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var (ar, _) in Seed.Categories)
            {
                migrationBuilder.UpdateData("categories", "name_ar", ar, "name_ar_norm", ar);
            }
        }
    }
}
