using GeoAssets.Api.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace GeoAssets.Tests.Unit.Map;

/// <summary>
/// The <c>--seed-demo</c> gate of task-specs T-13 Q4: a whole number 1–100,000 and only Development or Testing.
/// </summary>
public class DemoSeedTests
{
    private static IConfiguration Configuration(string? value) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [DemoSeed.SettingKey] = value })
            .Build();

    [Fact]
    public void DemoSeed_Requested_IsNullWithoutTheSetting()
    {
        Assert.Null(DemoSeed.Requested(new ConfigurationBuilder().Build()));
        Assert.Null(DemoSeed.Requested(Configuration(null)));
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("10000", 10000)]
    [InlineData("100000", 100000)]
    public void DemoSeed_Requested_ReadsTheOneShotCount(string raw, int expected) =>
        Assert.Equal(expected, DemoSeed.Requested(Configuration(raw)));

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("100001")]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("1.5")]
    public void DemoSeed_Requested_RejectsCountsOutsideTheRange(string raw)
    {
        var error = Assert.Throws<InvalidOperationException>(() => DemoSeed.Requested(Configuration(raw)));
        Assert.Contains(DemoSeed.Flag, error.Message);
        Assert.Contains("100000", error.Message);
    }

    [Theory]
    [InlineData("Development", true)]
    [InlineData("Testing", true)]
    [InlineData("Production", false)]
    [InlineData("Staging", false)]
    public void DemoSeed_IsAllowedOnlyInDevelopmentOrTesting(string environment, bool allowed)
    {
        var host = new EnvironmentStub(environment);

        if (allowed)
        {
            DemoSeed.EnsureAllowed(host);
            return;
        }

        var error = Assert.Throws<InvalidOperationException>(() => DemoSeed.EnsureAllowed(host));
        Assert.Contains(DemoSeed.Flag, error.Message);
        Assert.Contains("Development", error.Message);
        Assert.Contains("Testing", error.Message);
        Assert.Contains(environment, error.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100001)]
    public async Task DemoSeed_RunAsync_RejectsCountsOutsideTheRange_BeforeTouchingTheDatabase(int count) =>
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => DemoSeed.RunAsync(null!, count));

    private sealed class EnvironmentStub(string environment) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environment;
        public string ApplicationName { get; set; } = "GeoAssets.Api";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
