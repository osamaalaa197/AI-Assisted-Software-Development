using GeoAssets.Api.Features.Health;
using GeoAssets.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

StartupChecks.EnsureRequiredSettings(app.Configuration, app.Environment);

var tileOrigin = SecurityHeaders.TileOrigin(app.Configuration["Map:TileUrl"])!;
app.UseSecurityHeaders(SecurityHeaders.ContentSecurityPolicy(tileOrigin));
app.UseHsts();

app.MapHealthEndpoints();

app.Run();
