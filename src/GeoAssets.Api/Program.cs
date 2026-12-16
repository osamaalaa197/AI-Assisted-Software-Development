using GeoAssets.Api.Data;
using GeoAssets.Api.Features.Auth;
using GeoAssets.Api.Features.Health;
using GeoAssets.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>((services, options) =>
    AppDbContext.Configure(options, services.GetRequiredService<IConfiguration>().GetConnectionString("Default")!));
builder.AddGeoAssetsDataProtection();
builder.AddGeoAssetsAuth();
builder.AddGeoAssetsRequestProtection();

var app = builder.Build();

StartupChecks.EnsureRequiredSettings(app.Configuration, app.Environment);
DataProtectionSetup.WarnWhenUnencrypted(app);
await DatabaseStartup.RunAsync(app.Services);

app.UseGeoAssetsForwardedHeaders();
var tileOrigin = SecurityHeaders.TileOrigin(app.Configuration["Map:TileUrl"])!;
app.UseSecurityHeaders(SecurityHeaders.ContentSecurityPolicy(tileOrigin));
app.UseHsts();
app.UseProblemExceptionHandler();
app.UseGeoAssetsAuth();
app.UseGeoAssetsRequestProtection();

app.MapHealthEndpoints();
app.MapAuthEndpoints();

app.Run();
