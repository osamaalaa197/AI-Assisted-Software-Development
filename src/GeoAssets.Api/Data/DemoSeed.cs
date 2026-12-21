using System.Globalization;
using GeoAssets.Api.Shared;
using GeoAssets.Api.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace GeoAssets.Api.Data;

/// <summary>
/// One-shot demo seeder for <c>--seed-demo N</c> (task-specs T-13 Q4): applies migrations, seeds the three
/// categories, then adds N deterministic active assets at fixed inland city areas inside the Saudi boundary.
/// Allowed only in Development or the Testing environment, never in Production; it appends to the current database
/// and never deletes anything. The caller exits without serving requests.
/// </summary>
public static class DemoSeed
{
    /// <summary>Configuration key the command line <c>--seed-demo N</c> binds to.</summary>
    public const string SettingKey = "seed-demo";
    public const string Flag = "--seed-demo";
    public const string TestingEnvironment = "Testing";
    public const int MinCount = 1;
    public const int MaxCount = 100_000;

    // Fixed inland city centres, each far enough from the border and the coast for the ±0.0504° jitter to stay
    // inside the boundary. Jitter (±0.0504° ≈ ±5.6 km) gives many distinct points per city without randomness.
    private static readonly (double Lat, double Lng)[] Places =
    [
        (24.7136, 46.6753), // Riyadh
        (21.3891, 39.8579), // Makkah
        (24.4672, 39.6111), // Madinah
        (26.3260, 43.9750), // Buraydah
        (28.3835, 36.5662), // Tabuk
        (18.2164, 42.5053), // Abha
        (27.5114, 41.7208), // Hail
        (21.2703, 40.4158), // Taif
        (29.9697, 40.2063), // Sakaka
    ];

    private const double JitterDegrees = 0.0001;
    private const int JitterSpan = 1009;
    private const int JitterHalf = JitterSpan / 2;

    public sealed record Result(int Created, int TotalActive);

    /// <summary>
    /// Reads the one-shot setting: null when the flag is absent, otherwise the count 1–100,000. An unparsable or
    /// out-of-range value stops the start with a clear message before anything else runs.
    /// </summary>
    public static int? Requested(IConfiguration configuration)
    {
        var raw = configuration[SettingKey];
        if (raw is null) return null;
        if (int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var count)
            && count >= MinCount && count <= MaxCount)
        {
            return count;
        }
        throw new InvalidOperationException(
            $"{Flag} needs a whole number from {MinCount} to {MaxCount} (got '{raw}').");
    }

    /// <summary>Refuses demo seeding outside Development and the Testing environment (never in Production).</summary>
    public static void EnsureAllowed(IHostEnvironment environment)
    {
        if (environment.IsDevelopment() || environment.IsEnvironment(TestingEnvironment)) return;
        throw new InvalidOperationException(
            $"GeoAssets cannot start with {Flag}: demo seeding is allowed only in Development or the " +
            $"{TestingEnvironment} environment, not in '{environment.EnvironmentName}'. Remove {Flag} and start again.");
    }

    /// <summary>
    /// Migrates, seeds the categories when missing and inserts <paramref name="count"/> active demo assets. Existing
    /// rows are never touched: running it again appends another <paramref name="count"/> assets.
    /// </summary>
    public static async Task<Result> RunAsync(AppDbContext db, int count, CancellationToken cancel = default)
    {
        if (count < MinCount || count > MaxCount)
            throw new ArgumentOutOfRangeException(nameof(count), count, $"{Flag} needs a whole number from {MinCount} to {MaxCount}.");

        await db.Database.MigrateAsync(cancel);
        await Seed.CategoriesAsync(db, cancel);

        var categoryIds = await db.Categories.AsNoTracking()
            .OrderBy(c => c.Id)
            .Select(c => c.Id)
            .ToArrayAsync(cancel);
        if (categoryIds.Length == 0)
            throw new InvalidOperationException("Demo seed needs at least one category.");

        var names = new string[count];
        var searchNames = new string[count];
        var categoryArray = new int[count];
        var statuses = new string[count];
        var lats = new double[count];
        var lngs = new double[count];

        for (var i = 0; i < count; i++)
        {
            var place = Places[i % Places.Length];
            var name = $"Demo asset {i + 1:D5}";
            names[i] = name;
            searchNames[i] = ArabicText.Normalise(name);
            categoryArray[i] = categoryIds[i % categoryIds.Length];
            statuses[i] = (i % 10) switch
            {
                7 or 8 => AssetStatuses.NeedsMaintenance,
                9 => AssetStatuses.OutOfService,
                _ => AssetStatuses.Good,
            };
            lats[i] = place.Lat + (((i * 37) % JitterSpan) - JitterHalf) * JitterDegrees;
            lngs[i] = place.Lng + (((i * 53) % JitterSpan) - JitterHalf) * JitterDegrees;
        }

        // The context's own connection: `GetConnectionString()` hides the password (Persist Security Info=false).
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        await db.Database.OpenConnectionAsync(cancel);
        try
        {
            return await InsertAsync(connection, names, categoryArray, statuses, lats, lngs, searchNames, cancel);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private static async Task<Result> InsertAsync(
        NpgsqlConnection connection, string[] names, int[] categoryArray, string[] statuses,
        double[] lats, double[] lngs, string[] searchNames, CancellationToken cancel)
    {
        int created;
        await using (var insert = new NpgsqlCommand("""
            WITH input AS (
                SELECT name, category_id, status, lat, lng, search_name, ord
                FROM unnest(@names, @category_ids, @statuses, @lats, @lngs, @search_names)
                     WITH ORDINALITY AS t(name, category_id, status, lat, lng, search_name, ord)
            ), numbered AS (
                SELECT name, category_id, status, lat, lng, search_name,
                       'AST-' || lpad(nextval('asset_number_seq')::text, 6, '0') AS asset_number
                FROM input
                ORDER BY ord
            )
            INSERT INTO assets (asset_number, name, category_id, status, location, search_text)
            SELECT asset_number, name, category_id, status,
                   ST_SetSRID(ST_MakePoint(lng, lat), 4326)::geography,
                   search_name || ' ' || lower(asset_number)
            FROM numbered
            """, connection))
        {
            insert.Parameters.Add(new NpgsqlParameter("names", NpgsqlDbType.Array | NpgsqlDbType.Text) { Value = names });
            insert.Parameters.Add(new NpgsqlParameter("category_ids", NpgsqlDbType.Array | NpgsqlDbType.Integer) { Value = categoryArray });
            insert.Parameters.Add(new NpgsqlParameter("statuses", NpgsqlDbType.Array | NpgsqlDbType.Text) { Value = statuses });
            insert.Parameters.Add(new NpgsqlParameter("lats", NpgsqlDbType.Array | NpgsqlDbType.Double) { Value = lats });
            insert.Parameters.Add(new NpgsqlParameter("lngs", NpgsqlDbType.Array | NpgsqlDbType.Double) { Value = lngs });
            insert.Parameters.Add(new NpgsqlParameter("search_names", NpgsqlDbType.Array | NpgsqlDbType.Text) { Value = searchNames });
            created = await insert.ExecuteNonQueryAsync(cancel);
        }

        int totalActive;
        await using (var total = new NpgsqlCommand("SELECT count(*)::int FROM assets WHERE NOT is_archived", connection))
            totalActive = (int)(await total.ExecuteScalarAsync(cancel))!;

        return new Result(created, totalActive);
    }
}
