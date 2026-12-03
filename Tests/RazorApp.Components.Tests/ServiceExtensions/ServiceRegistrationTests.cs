using DocumentNavi.ServiceExtensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Razor.Helpers;
using Razor.Navigation;

namespace RazorApp.Components.Tests.ServiceExtensions;

/// <summary>
/// Unit tests for <see cref="ServiceRegistration"/>.
/// </summary>
public class ServiceRegistrationTests
{
    /// <summary>
    /// Verifies that AddAppServices returns the same builder instance for fluent chaining.
    /// </summary>
    [Fact]
    public void AddAppServices_WhenCalled_ReturnsSameBuilder()
    {
        var builder = WebApplication.CreateBuilder();

        var result = builder.AddAppServices();

        Assert.Same(builder, result);
    }

    /// <summary>
    /// Verifies that AddAppServices registers a scoped HttpClient.
    /// </summary>
    [Fact]
    public void AddAppServices_WhenCalled_RegistersScopedHttpClient()
    {
        var builder = WebApplication.CreateBuilder();

        builder.AddAppServices();

        Assert.Contains(
            builder.Services,
            s => s.ServiceType == typeof(HttpClient) && s.Lifetime == ServiceLifetime.Scoped);
    }

    /// <summary>
    /// Verifies that the HttpClient factory uses the NavigationManager's BaseUri.
    /// </summary>
    [Fact]
    public void AddAppServices_HttpClientFactory_UsesNavigationManagerBaseUri()
    {
        var builder = WebApplication.CreateBuilder();
        builder.AddAppServices();

        var navDescriptor = builder.Services.FirstOrDefault(s => s.ServiceType == typeof(NavigationManager));
        if (navDescriptor is not null)
        {
            builder.Services.Remove(navDescriptor);
        }

        builder.Services.AddScoped<NavigationManager>(_ => new TestNavigationManager("https://unit-test.local/"));

        using var provider = builder.Services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var httpClient = scope.ServiceProvider.GetRequiredService<HttpClient>();

        Assert.NotNull(httpClient.BaseAddress);
        Assert.Equal("https://unit-test.local/", httpClient.BaseAddress!.ToString());
    }

    /// <summary>
    /// Verifies that AddAppServices configures AutoMenuOptions.PagesRootRelativePath
    /// to the expected "Components/Pages" location, exercising the options callback.
    /// </summary>
    [Fact]
    public void AddAppServices_WhenOptionsResolved_SetsPagesRootRelativePath()
    {
        var builder = WebApplication.CreateBuilder();

        builder.AddAppServices();

        using var provider = builder.Services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<AutoMenuOptions>>().Value;

        Assert.Equal(Path.Combine("Components", "Pages"), options.PagesRootRelativePath);
    }

    /// <summary>
    /// Test NavigationManager exposing a configurable BaseUri.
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

