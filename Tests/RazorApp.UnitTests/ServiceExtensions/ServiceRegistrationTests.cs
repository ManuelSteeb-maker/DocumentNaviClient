using DocumentNavi.ServiceExtensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Razor.Navigation;

namespace RazorApp.UnitTests.ServiceExtensions;

/// <summary>
/// Unit tests for <see cref="ServiceRegistration.AddAppServices"/>.
/// </summary>
public class ServiceRegistrationTests
{
    /// <summary>
    /// Creates a minimal <see cref="WebApplicationBuilder"/> instance for tests.
    /// </summary>
    private static WebApplicationBuilder CreateBuilder()
    {
        return WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Development",
            ApplicationName = typeof(ServiceRegistrationTests).Assembly.GetName().Name,
        });
    }

    /// <summary>
    /// Verifies that <see cref="ServiceRegistration.AddAppServices"/> returns the same builder for chaining.
    /// </summary>
    [Fact]
    public void AddAppServices_WhenCalled_ReturnsSameBuilderInstance()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        var result = builder.AddAppServices();

        // Assert
        Assert.Same(builder, result);
    }

    /// <summary>
    /// Verifies that <see cref="ServiceRegistration.AddAppServices"/> registers <c>AppState</c> as scoped.
    /// </summary>
    [Fact]
    public void AddAppServices_WhenCalled_RegistersAppStateScoped()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.AddAppServices();

        // Assert
        var descriptor = builder.Services.FirstOrDefault(d =>
            d.ServiceType.Name == "AppState");
        Assert.NotNull(descriptor);
        Assert.Equal(ServiceLifetime.Scoped, descriptor!.Lifetime);
    }

    /// <summary>
    /// Verifies that <see cref="ServiceRegistration.AddAppServices"/> registers a scoped <see cref="HttpClient"/>
    /// whose <c>BaseAddress</c> is taken from the <see cref="NavigationManager"/>.
    /// </summary>
    [Fact]
    public void AddAppServices_WhenResolvingHttpClient_UsesNavigationManagerBaseUri()
    {
        // Arrange
        var builder = CreateBuilder();
        const string baseUri = "https://example.test/";

        // Act
        builder.AddAppServices();
        // Override the NavigationManager registered by AddInteractiveServerComponents.
        builder.Services.AddScoped<NavigationManager>(_ => new TestNavigationManager(baseUri));
        using var provider = builder.Services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var httpClient = scope.ServiceProvider.GetRequiredService<HttpClient>();

        // Assert
        Assert.NotNull(httpClient);
        Assert.Equal(new Uri(baseUri), httpClient.BaseAddress);
    }

    /// <summary>
    /// Verifies that the registered <see cref="HttpClient"/> factory is present in the service collection.
    /// </summary>
    [Fact]
    public void AddAppServices_WhenCalled_RegistersHttpClient()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.AddAppServices();

        // Assert
        var descriptor = builder.Services.LastOrDefault(d => d.ServiceType == typeof(HttpClient));
        Assert.NotNull(descriptor);
    }

    /// <summary>
    /// Verifies that the options callback passed to AddAutoMenu configures
    /// <see cref="AutoMenuOptions.PagesRootRelativePath"/> to "Components/Pages".
    /// </summary>
    [Fact]
    public void AddAppServices_WhenOptionsResolved_SetsPagesRootRelativePath()
    {
        // Arrange
        var builder = CreateBuilder();

        // Act
        builder.AddAppServices();
        using var provider = builder.Services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<AutoMenuOptions>>().Value;

        // Assert
        Assert.Equal(Path.Combine("Components", "Pages"), options.PagesRootRelativePath);
    }

    /// <summary>
    /// Minimal <see cref="NavigationManager"/> used to supply a base URI in tests.
    /// </summary>
    private sealed class TestNavigationManager : NavigationManager
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TestNavigationManager"/> class.
        /// </summary>
        /// <param name="baseUri">The base URI to expose.</param>
        public TestNavigationManager(string baseUri)
        {
            Initialize(baseUri, baseUri);
        }
    }
}
