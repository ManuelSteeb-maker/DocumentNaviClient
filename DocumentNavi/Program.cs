using DocumentNavi.ServiceExtensions;
using Razor.ServiceExtensions;
using Serilog;
using DocumentNavi.Components;

// Entry point and configuration for the DocumentNavi Blazor Server application.
// Initializes the application with dependency injection, services, and middleware pipeline. 
var builder = WebApplication.CreateBuilder(args);

var appConfigEnvironment = Environment.GetEnvironmentVariable("APP_CONFIG_ENV");
if (!string.IsNullOrWhiteSpace(appConfigEnvironment))
{
    builder.Configuration.AddJsonFile($"appsettings.{appConfigEnvironment}.json", optional: true, reloadOnChange: true);
    builder.Configuration.AddEnvironmentVariables();
}
builder.Host.UseSerilog((context, services, loggerConfiguration) =>
{
    loggerConfiguration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console();
});

// Add all application services
builder.AddAppServices();
var app = builder.Build();

app.Logger.LogInformation("Environment Name: {EnvironmentName}", app.Environment.EnvironmentName);
app.UseSerilogRequestLogging();

if (app.Configuration.GetValue<bool>("Diagnostics:LogConfigurationDebugView") && app.Configuration is IConfigurationRoot configurationRoot)
{
    if (app.Logger.IsEnabled(LogLevel.Information)) app.Logger.LogInformation("Configuration debug view:{NewLine}{ConfigurationDebugView}", Environment.NewLine, configurationRoot.GetDebugView());
}

// Configure the HTTP request pipeline
app.ConfigureMiddleware<App>(app => app.MapApiEndpoints());

app.Run();
