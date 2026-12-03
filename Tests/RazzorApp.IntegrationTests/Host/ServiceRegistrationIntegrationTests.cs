using DocumentNavi.ServiceExtensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace RazorApp.IntegrationTests.Host;

/// <summary>
/// Integration tests for host-level service registration in DocumentNavi and LilyMassage.
/// </summary>
public class ServiceRegistrationIntegrationTests
{
    /// <summary>The DocumentNavi review menu state is registered per user scope, never as shared singleton state.</summary>
    [Fact]
    public void DocumentNavi_AddAppServices_RegistersScopedReviewQueueState()
    {
        var builder = WebApplication.CreateBuilder();
        ServiceRegistration.AddAppServices(builder);
        var state = Assert.Single(builder.Services, s => s.ServiceType == typeof(DocumentNavi.Services.Documents.DocumentReviewQueueState));
        Assert.Equal(ServiceLifetime.Scoped, state.Lifetime);
    }

    /// <summary>
    /// Verifies that DocumentNavi host registration wires an HttpClient using the current NavigationManager base URI.
    /// </summary>
    [Fact]
    public void DocumentNavi_AddAppServices_WhenHostScopeResolvesHttpClient_UsesNavigationBaseUri()
    {
        var builder = WebApplication.CreateBuilder();
        ServiceRegistration.AddAppServices(builder);

        builder.Services.AddScoped<NavigationManager>(_ => new TestNavigationManager("https://DocumentNavi-host.local/"));

        using var provider = builder.Services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var httpClient = scope.ServiceProvider.GetRequiredService<HttpClient>();

        Assert.NotNull(httpClient.BaseAddress);
        Assert.Equal("https://documentnavi-host.local/", httpClient.BaseAddress!.ToString());
    }

    /// <summary>
    /// Test implementation of <see cref="NavigationManager"/>.
    /// </summary>
    private sealed class TestNavigationManager : NavigationManager
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TestNavigationManager"/> class.
        /// </summary>
        /// <param name="baseUri">Base URI exposed by the navigation manager.</param>
        public TestNavigationManager(string baseUri)
        {
            Initialize(baseUri, baseUri);
        }
    }
}
