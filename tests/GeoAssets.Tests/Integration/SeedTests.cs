namespace GeoAssets.Tests.Integration;

/// <summary>
/// T-02 part 4: first-start seed. TC-025 (categories) is closed here; the first-admin cases exercise the seed that
/// TC-004 builds on (TC-004 itself is owned by T-04, which adds sign-in).
/// </summary>
[Collection(PostGisCollection.Name)]
public class SeedTests(PostGisFixture db)
{
    [Fact]
    public async Task TC025_FreshInstallation_StreetLightsTreesSignboardsExist_InArabicAndEnglish()
    {
        var connectionString = await StartFreshAsync();

        var categories = await Db.ListAsync<string>(connectionString,
            "SELECT name_en || '|' || name_ar || '|' || name_ar_norm FROM categories ORDER BY id");

        Assert.Equal(
        [
            "Street lights|أعمدة الإنارة|اعمده الاناره", // name_ar_norm = ArabicText.Normalise(name_ar) since T-06
            "Trees|الأشجار|الاشجار",
            "Signboards|اللوحات الإرشادية|اللوحات الارشاديه",
        ], categories);
    }

    [Fact]
    public async Task TC025_Restart_CategoriesAreNotSeededTwice()
    {
        var connectionString = await StartFreshAsync();

        Start(connectionString);

        Assert.Equal(3, await Db.ScalarAsync<long>(connectionString, "SELECT count(*) FROM categories"));
    }

    [Fact]
    public async Task TC025_FreshInstallation_DataProtectionKeyRowIsWritten()
    {
        var connectionString = await StartFreshAsync();

        var keys = await Db.ScalarAsync<long>(connectionString, "SELECT count(*) FROM data_protection_keys");

        Assert.True(keys >= 1);
    }

    [Fact]
    public async Task TC025_DataProtectionKey_IsEncryptedWithTheCertificate_WhenOneIsConfigured()
    {
        var dir = Directory.CreateTempSubdirectory("geoassets-dp-").FullName;
        try
        {
            var connectionString = await db.CreateEmptyDatabaseAsync();
            var settings = new Dictionary<string, string?>
            {
                ["DataProtection:CertificatePath"] = TestCertificate.WritePfx(dir),
                ["DataProtection:CertificatePassword"] = TestCertificate.Password,
            };
            Start(connectionString, settings);
            Start(connectionString, settings); // a restart reads and decrypts the same key ring

            var xml = await Db.ScalarAsync<string>(connectionString, "SELECT xml FROM data_protection_keys LIMIT 1");
            var keys = await Db.ScalarAsync<long>(connectionString, "SELECT count(*) FROM data_protection_keys");

            Assert.Contains("EncryptedData", xml);
            Assert.DoesNotContain("<masterKey", xml);
            Assert.Equal(1, keys);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task TC004_FreshInstallation_FirstAdminIsCreatedFromSettings_WithAHashedPassword()
    {
        var connectionString = await StartFreshAsync();

        var admin = await Db.ScalarAsync<string>(connectionString,
            "SELECT username || '|' || full_name || '|' || role || '|' || is_active FROM users");
        var hash = await Db.ScalarAsync<string>(connectionString, "SELECT password_hash FROM users");

        Assert.Equal($"{ApiFactory.AdminUsername}|{ApiFactory.AdminUsername}|ADMIN|true", admin);
        Assert.DoesNotContain(ApiFactory.AdminPassword, hash);
        Assert.StartsWith("AQAAAA", hash); // ASP.NET Core Identity PasswordHasher v3 format
    }

    [Fact]
    public async Task TC004_Restart_AdminIsNotRecreated_AndVariablesAreNotNeededAnyMore()
    {
        var connectionString = await StartFreshAsync();

        Start(connectionString, NoAdminVariables());

        Assert.Equal(1, await Db.ScalarAsync<long>(connectionString, "SELECT count(*) FROM users"));
    }

    [Theory]
    [InlineData(null, null, "GEOASSETS_ADMIN_USERNAME")]
    [InlineData("admin", "short7c", "GEOASSETS_ADMIN_PASSWORD")]
    [InlineData("ad", "long-enough-password", "GEOASSETS_ADMIN_USERNAME")]
    [InlineData("has space", "long-enough-password", "GEOASSETS_ADMIN_USERNAME")]
    [InlineData("bidi\u202Eadmin", "long-enough-password", "GEOASSETS_ADMIN_USERNAME")]
    public async Task TC004_FreshInstallation_RefusesToStart_WhenAdminVariablesAreMissingOrInvalid(
        string? username, string? password, string expectedInMessage)
    {
        var connectionString = await db.CreateEmptyDatabaseAsync();
        var settings = new Dictionary<string, string?>
        {
            ["GEOASSETS_ADMIN_USERNAME"] = username,
            ["GEOASSETS_ADMIN_PASSWORD"] = password,
        };

        var error = Assert.ThrowsAny<InvalidOperationException>(() => Start(connectionString, settings));

        Assert.Contains(expectedInMessage, error.Message);
        Assert.DoesNotContain("long-enough-password", error.Message);
        Assert.Equal(0, await Db.ScalarAsync<long>(connectionString, "SELECT count(*) FROM users"));
    }

    private static Dictionary<string, string?> NoAdminVariables() => new()
    {
        ["GEOASSETS_ADMIN_USERNAME"] = "",
        ["GEOASSETS_ADMIN_PASSWORD"] = "",
    };

    private async Task<string> StartFreshAsync()
    {
        var connectionString = await db.CreateEmptyDatabaseAsync();
        Start(connectionString);
        return connectionString;
    }

    private static void Start(string connectionString, IReadOnlyDictionary<string, string?>? settings = null)
    {
        using var factory = new ApiFactory(connectionString, settings: settings);
        factory.CreateClient().Dispose();
    }
}
