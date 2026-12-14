using DocumentNavi.ServiceExtensions;
using Microsoft.AspNetCore.DataProtection;
using Razor.ServiceExtensions;
using Serilog;
using DocumentNavi.Components;
using StackExchange.Redis;

public partial class Program
{
    private static void Main(string[] args)
    {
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

        if (builder.Environment.IsDevelopment())
        {
            builder.Configuration.AddUserSecrets<Program>();
            var keyPath = builder.Configuration["DataProtection:KeyRingPath"];

            Console.WriteLine($"KeyPath vorhanden: {!string.IsNullOrWhiteSpace(keyPath)}");
        }
        // Add all application services
        builder.AddAppServices();
        var useDevelopmentAuthentication = builder.Environment.IsDevelopment()
            && builder.Configuration.GetValue<bool>("Auth:DisableAuth");
        if (!useDevelopmentAuthentication)
        {
            var keyPath = builder.Configuration["DataProtection:KeyRingPath"]
                ?? throw new InvalidOperationException("DataProtection:KeyRingPath is required.");
            if (string.IsNullOrWhiteSpace(keyPath))
                throw new InvalidOperationException("DataProtection:KeyRingPath is required.");
            builder.Services.AddDataProtection()
                .SetApplicationName("DocumentNavi")
                .PersistKeysToFileSystem(new DirectoryInfo(keyPath));

            var redisConnection = builder.Configuration.GetConnectionString("Redis");
            if (string.IsNullOrWhiteSpace(redisConnection))
                throw new InvalidOperationException("ConnectionStrings:Redis is required.");
            var redisOptions = ConfigurationOptions.Parse(redisConnection);
            if (!redisOptions.Ssl || string.IsNullOrWhiteSpace(redisOptions.Password))
                throw new InvalidOperationException("Redis must use TLS and authentication.");
            builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisOptions));
            builder.Services.AddRedisAuthenticationTicketStore();
            builder.AddKeycloakAuthentication();
        }
        var app = builder.Build();

        app.Logger.LogInformation("Environment Name: {EnvironmentName}", app.Environment.EnvironmentName);
        app.UseSerilogRequestLogging();

        // Configure the HTTP request pipeline
        if (!useDevelopmentAuthentication)
            app.UseKeycloakAuthentication();
        app.ConfigureMiddleware<App>(endpoints =>
        {
            endpoints.MapApiEndpoints();
            if (!useDevelopmentAuthentication)
            {
                endpoints.MapExternalLogin(KeycloakAuthenticationExtensions.OpenIdConnectScheme);
                endpoints.MapKeycloakLogout();
            }
        });

        app.Run();
    }
}