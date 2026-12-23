using GeoAssets.Api.Data;
using GeoAssets.Api.Features.Assets;
using GeoAssets.Api.Features.Assets.Rules;
using GeoAssets.Api.Features.Auth;
using GeoAssets.Api.Features.Categories;
using GeoAssets.Api.Features.Config;
using GeoAssets.Api.Features.Dashboard;
using GeoAssets.Api.Features.Health;
using GeoAssets.Api.Features.Map;
using GeoAssets.Api.Features.Proximity;
using GeoAssets.Api.Features.Search;
using GeoAssets.Api.Features.Users;
using GeoAssets.Api.Infrastructure;
using GeoAssets.Api.Shared;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.ResponseCompression;

var builder = WebApplication.CreateBuilder(args);

// Hosting behind a TLS-terminating proxy (e.g. Render): the proxy holds the public certificate and forwards plain
// HTTP to whatever port it assigns via PORT, so Kestrel listens there instead of binding its own HTTPS endpoint
// (StartupChecks skips the certificate checks in this mode too). Local/VPS Docker (ADR-007, ADR-011) is unaffected:
// Hosting__BehindTlsProxy is unset there, so this block does not run and Kestrel still binds HTTPS on 8443 as before.
if (builder.Configuration.GetValue<bool>("Hosting:BehindTlsProxy"))
{
    var port = Environment.GetEnvironmentVariable("PORT") ?? "10000";
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Services.AddDbContext<AppDbContext>((services, options) =>
    AppDbContext.Configure(options, services.GetRequiredService<IConfiguration>().GetConnectionString("Default")!));
builder.AddGeoAssetsDataProtection();
builder.AddGeoAssetsAuth();
builder.AddGeoAssetsRequestProtection();
builder.Services.AddSingleton<IPhotoStore, FilePhotoStore>();
builder.Services.AddScoped<IAssetSearch, PgTrigramAssetSearch>();
builder.Services.AddScoped<IAssetPoints, PgAssetPoints>();
// gzip/Brotli response compression for JSON answers, also over HTTPS (task-specs T-13 Q3).
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ["application/json", "application/problem+json"];
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = PhotoRules.MaxRequestBytes);
// OpenAPI document of the contract (task-specs T-03 Q2, D-48): served only in Development (api-contract).
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseResponseCompression();

// One-shot demo seeder (task-specs T-13 Q4): `--seed-demo N` migrates, seeds the categories and adds N demo
// assets, prints the counts and exits without serving. Development/Testing only; checked before every other
// start-up requirement, so Production refuses it before any certificate, admin or database work.
if (DemoSeed.Requested(app.Configuration) is { } demoSeedCount)
{
    DemoSeed.EnsureAllowed(app.Environment);
    if (string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("Default")))
    {
        throw new InvalidOperationException(
            $"GeoAssets cannot run {DemoSeed.Flag}: ConnectionStrings__Default is not set (copy .env.example to .env).");
    }

    await using var demoScope = app.Services.CreateAsyncScope();
    var seeded = await DemoSeed.RunAsync(demoScope.ServiceProvider.GetRequiredService<AppDbContext>(), demoSeedCount);
    Console.WriteLine($"Demo seed: created {seeded.Created} assets; {seeded.TotalActive} active assets in the database.");
    return;
}

// The build writes the OpenAPI document by running this entry point without settings or a database
// (GetDocument.Insider, task-specs T-03 Q2): it only needs the endpoints, so start-up work is skipped there.
if (!OpenApiDocumentBuild.IsRunning)
{
    StartupChecks.EnsureRequiredSettings(app.Configuration, app.Environment);
    DataProtectionSetup.WarnWhenUnencrypted(app);
    await DatabaseStartup.RunAsync(app.Services);

    app.UseGeoAssetsForwardedHeaders();
    var tileOrigin = SecurityHeaders.TileOrigin(app.Configuration["Map:TileUrl"])!;
    app.UseSecurityHeaders(SecurityHeaders.ContentSecurityPolicy(tileOrigin));
    app.UseHsts();
}
app.UseProblemExceptionHandler();

// The built SPA (web/ → wwwroot) is served by the API (ADR-001, task-specs T-03 Q1): static files after the
// security headers and before authentication, so the app's files load without a session (T-04 deny by default
// covers endpoints); any other non-file path gets index.html for the client router, never a path under /api.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseGeoAssetsAuth();
app.UseGeoAssetsRequestProtection();

app.MapHealthEndpoints();
app.MapConfigEndpoints();
app.MapAuthEndpoints();
app.MapCategoryEndpoints();
app.MapDashboardEndpoints();
app.MapAssetEndpoints();
app.MapProximityEndpoints();
app.MapSearchEndpoints();
app.MapMapEndpoints();
app.MapUsersEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Unknown API paths: 404 for a signed-in user, 401 without a session (deny by default, ADR-007 RV-SEC-18).
app.MapFallback("/api/{**path}", () => Results.NotFound()).ExcludeFromDescription();
// The SPA shell is public: its routes decide on sign-in through GET /api/auth/me (T-05).
app.MapFallbackToFile("index.html").AllowAnonymous();

app.Run();
