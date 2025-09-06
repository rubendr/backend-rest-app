using ConfigServer.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(7000);
});

// Optional: load auth credentials from appsettings.json or environment
builder.Configuration.AddJsonFile("appsettings.json", optional: true);

// Register the config service - uses Configs folder by default
builder.Services.AddSingleton<ConfigServer.Services.FileConfigService>(sp =>
    new ConfigServer.Services.FileConfigService(Path.Combine(AppContext.BaseDirectory, "Configs")));


// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();
// 🔐 Add Basic Auth middleware before mapping endpoints
app.UseMiddleware<BasicAuthMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Minimal API endpoints
app.MapGet("/config/{appName}", async (string appName, FileConfigService service, CancellationToken ct) =>
{
    var dict = await service.GetConfigAsync(appName, profile: null, ct);
    return dict.Any()
        ? Results.Ok(dict)
        : Results.NotFound(new { message = $"No configuration found for app '{appName}'." });
});

app.MapGet("/config/{appName}/{profile}", async (string appName, string profile, FileConfigService service, CancellationToken ct) =>
{
    var dict = await service.GetConfigAsync(appName, profile, ct);
    return dict.Any()
        ? Results.Ok(dict)
        : Results.NotFound(new { message = $"No configuration found for app '{appName}' with profile '{profile}'." });
});

app.Run();
