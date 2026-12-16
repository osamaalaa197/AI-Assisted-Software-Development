using GeoAssets.Api.Features.Health;
using GeoAssets.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

StartupChecks.EnsureRequiredSettings(app.Configuration, app.Environment);

app.MapHealthEndpoints();

app.Run();
