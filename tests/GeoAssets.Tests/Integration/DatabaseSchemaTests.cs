namespace GeoAssets.Tests.Integration;

/// <summary>
/// T-02 part 1 check, under TC-025 (fresh installation): starting the app on an empty database applies the
/// initial migration and creates every table, extension, sequence and index of data-model v1.4.
/// </summary>
[Collection(PostGisCollection.Name)]
public class DatabaseSchemaTests(PostGisFixture db)
{
    private static readonly string[] DataModelTables =
    [
        "assets", "boundary_source", "categories", "data_protection_keys", "ksa_boundary",
        "login_failures", "user_sessions", "users",
    ];

    [Fact]
    public async Task TC025_FreshInstallation_MigrationCreatesEveryDataModelTable()
    {
        var connectionString = await StartOnEmptyDatabaseAsync();

        var tables = await Db.ListAsync<string>(connectionString,
            "SELECT table_name FROM information_schema.tables WHERE table_schema = 'public' " +
            "AND table_type = 'BASE TABLE' AND table_name NOT IN ('__EFMigrationsHistory', 'spatial_ref_sys') ORDER BY 1");

        Assert.Equal(DataModelTables, tables);
    }

    [Fact]
    public async Task TC025_FreshInstallation_ExtensionsAndAssetNumberSequenceExist()
    {
        var connectionString = await StartOnEmptyDatabaseAsync();

        var extensions = await Db.ListAsync<string>(connectionString,
            "SELECT extname FROM pg_extension WHERE extname IN ('postgis', 'pg_trgm', 'citext') ORDER BY 1");
        var maxValue = await Db.ScalarAsync<long>(connectionString,
            "SELECT max_value FROM pg_sequences WHERE sequencename = 'asset_number_seq'");

        Assert.Equal(["citext", "pg_trgm", "postgis"], extensions);
        Assert.Equal(999999, maxValue);
    }

    [Fact]
    public async Task TC025_FreshInstallation_ColumnTypesFollowTheDataModel()
    {
        var connectionString = await StartOnEmptyDatabaseAsync();

        var types = await Db.ListAsync<string>(connectionString, """
            SELECT table_name || '.' || column_name || ':' || udt_name FROM information_schema.columns
            WHERE table_schema = 'public' AND (table_name, column_name) IN (
              ('users','username'), ('categories','name_en'), ('assets','location'), ('ksa_boundary','geom'),
              ('login_failures','client_ip'), ('login_failures','username_norm'), ('user_sessions','ticket'),
              ('users','security_stamp'), ('assets','registered_at'))
            ORDER BY 1
            """);
        var geometryTypes = await Db.ListAsync<string>(connectionString,
            "SELECT f_table_name || ':' || upper(type) || ':' || srid FROM geometry_columns UNION ALL " +
            "SELECT f_table_name || ':' || upper(type) || ':' || srid FROM geography_columns ORDER BY 1");

        Assert.Equal(
        [
            "assets.location:geography", "assets.registered_at:timestamptz", "categories.name_en:citext",
            "ksa_boundary.geom:geometry", "login_failures.client_ip:inet", "login_failures.username_norm:citext",
            "user_sessions.ticket:bytea", "users.security_stamp:uuid", "users.username:citext",
        ], types);
        Assert.Equal(["assets:POINT:4326", "ksa_boundary:MULTIPOLYGON:4326"], geometryTypes);
    }

    [Fact]
    public async Task TC025_FreshInstallation_DataModelIndexesExist()
    {
        var connectionString = await StartOnEmptyDatabaseAsync();

        var indexes = await Db.ListAsync<string>(connectionString,
            "SELECT indexdef FROM pg_indexes WHERE schemaname = 'public' ORDER BY indexname");
        bool Has(string table, string fragment) =>
            indexes.Any(i => i.Contains($"ON public.{table} ") && i.Contains(fragment, StringComparison.Ordinal));

        Assert.True(Has("assets", "USING gist (location) WHERE (NOT is_archived)"));
        Assert.True(Has("assets", "USING gin (search_text gin_trgm_ops) WHERE (NOT is_archived)"));
        Assert.True(Has("assets", "(registered_at DESC, id DESC) WHERE (NOT is_archived)"));
        Assert.True(Has("assets", "(category_id, status) WHERE (NOT is_archived)"));
        Assert.True(Has("assets", "UNIQUE INDEX") && Has("assets", "(asset_number)"));
        Assert.True(Has("users", "UNIQUE INDEX") && Has("users", "(username)"));
        Assert.True(Has("categories", "(name_ar_norm)") && Has("categories", "(name_en)"));
        Assert.True(Has("ksa_boundary", "USING gist (geom)"));
        Assert.True(Has("user_sessions", "(user_id) WHERE (revoked_at IS NULL)"));
        Assert.True(Has("login_failures", "(username_norm, client_ip, failed_at)"));
    }

    [Fact]
    public async Task TC025_FreshInstallation_AssetNumberAndChecksFollowTheDataModel()
    {
        var connectionString = await StartOnEmptyDatabaseAsync();

        var number = await Db.ScalarAsync<string>(connectionString, """
            INSERT INTO categories (name_ar, name_ar_norm, name_en) VALUES ('اختبار', 'اختبار', 'Test-schema');
            INSERT INTO assets (name, category_id, status, location, search_text)
            SELECT 'x', id, 'GOOD', ST_MakePoint(46.6753, 24.7136)::geography, 'x' FROM categories WHERE name_en = 'Test-schema'
            RETURNING asset_number
            """);
        var badStatus = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => Db.ScalarAsync<object>(connectionString,
            "INSERT INTO assets (name, category_id, status, location, search_text) " +
            "SELECT 'x', id, 'BROKEN', ST_MakePoint(46.6753, 24.7136)::geography, 'x' FROM categories WHERE name_en = 'Test-schema'"));

        Assert.Matches("^AST-[0-9]{6}$", number);
        Assert.Equal("23514", badStatus.SqlState); // check_violation
    }

    [Fact]
    public async Task TC025_Restart_MigrationIsIdempotent()
    {
        var connectionString = await StartOnEmptyDatabaseAsync();

        using (var again = new ApiFactory(connectionString))
        {
            again.CreateClient().Dispose();
        }

        var applied = await Db.ScalarAsync<long>(connectionString, "SELECT count(*) FROM \"__EFMigrationsHistory\"");
        Assert.True(applied >= 1);
    }

    private async Task<string> StartOnEmptyDatabaseAsync()
    {
        var connectionString = await db.CreateEmptyDatabaseAsync();
        using var factory = new ApiFactory(connectionString);
        factory.CreateClient().Dispose();
        return connectionString;
    }
}
