using Bunit;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using System.Reflection;

namespace RazorApp.Components.Tests.Rendering;

/// <summary>
/// Rendering smoke tests for pages with runtime DI configuration.
/// </summary>
public class PageRenderingSmokeTests
{
    /// <summary>
    /// Verifies DocumentNavi pages render with configured services.
    /// </summary>
    [Fact]
    public async Task DocumentNaviPages_Render()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        RegisterDocumentNaviServices(ctx.Services);
        EnsureInitializedNavigationManager(ctx.Services, "https://DocumentNavi.test/");
        ctx.Services.ConfigureHttpClientDefaults(http =>
        {
            http.ConfigureHttpClient(client => client.BaseAddress ??= new Uri("https://DocumentNavi.test/"));
            http.ConfigurePrimaryHttpMessageHandler(() => new RegistrationSettingsHandler());
        });
        SetTenantId(ctx.Services, "DocumentNavi");

        var markups = new[]
        {
            ctx.Render<global::DocumentNavi.Components.Pages.Home>().Markup,
            ctx.Render<global::DocumentNavi.Components.Pages.About>().Markup,
            ctx.Render<global::DocumentNavi.Components.Pages.Contact>().Markup,
            ctx.Render<global::DocumentNavi.Components.Pages.Faq>().Markup,
            ctx.Render<global::DocumentNavi.Components.Pages.Login>().Markup,
            ctx.Render<global::DocumentNavi.Components.Pages.Register>().Markup,
            ctx.Render<global::DocumentNavi.Components.Pages.Administration.Admin>().Markup,
            ctx.Render<global::DocumentNavi.Components.Pages.Error>().Markup,
            ctx.Render<global::DocumentNavi.Components.Pages.NotFound>().Markup,
        };

        Assert.All(markups, markup => Assert.False(string.IsNullOrWhiteSpace(markup)));
    }

    /// <summary>The host login page starts a full OIDC challenge without collecting credentials.</summary>
    [Fact]
    public async Task LoginPage_RendersPasswordlessChallenge()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        RegisterDocumentNaviServices(ctx.Services);
        EnsureInitializedNavigationManager(ctx.Services, "https://documentnavi.test/");
        SetTenantId(ctx.Services, "DocumentNavi");

        var page = ctx.Render<global::DocumentNavi.Components.Pages.Login>();
        var link = page.Find("a");
        Assert.Equal("https://documentnavi.test/authentication/login", link.GetAttribute("href"));
        Assert.Equal("false", link.GetAttribute("data-enhance-nav"));
        Assert.Empty(page.FindAll("input"));
        Assert.Empty(page.FindAll("form"));
    }

    private static void SetTenantId(IServiceProvider services, string tenantId)
    {
        var languageService = services.GetService(typeof(Razor.Services.LanguageService));
        Assert.NotNull(languageService);

        var setTenantMethod = languageService!.GetType().GetMethod("SetTenantId", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.NotNull(setTenantMethod);

        setTenantMethod!.Invoke(languageService, [tenantId]);
    }

    private static void EnsureInitializedNavigationManager(IServiceCollection services, string baseUri)
    {
        var existingDescriptors = services.Where(d => d.ServiceType == typeof(NavigationManager)).ToList();
        foreach (var descriptor in existingDescriptors)
        {
            services.Remove(descriptor);
        }

        services.AddScoped<NavigationManager>(_ => new TestNavigationManager(baseUri));
    }

    private static void RegisterDocumentNaviServices(IServiceCollection services)
    {
        var builder = WebApplication.CreateBuilder();
        global::DocumentNavi.ServiceExtensions.ServiceRegistration.AddAppServices(builder);

        foreach (var descriptor in builder.Services)
        {
            if (descriptor.ServiceType == typeof(IJSRuntime) || descriptor.ServiceType == typeof(NavigationManager))
            {
                continue;
            }

            services.Add(descriptor);
        }
    }

    /// <summary>
    /// Initialized navigation manager for rendering tests.
    /// </summary>
    private sealed class RegistrationSettingsHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("{\"multiTenantEnabled\":false,\"registrationMode\":\"CreateTenant\"}", System.Text.Encoding.UTF8, "application/json")
            };
            return Task.FromResult(response);
        }
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TestNavigationManager"/> class.
        /// </summary>
        /// <param name="baseUri">Base URI to expose.</param>
        public TestNavigationManager(string baseUri)
        {
            Initialize(baseUri, baseUri);
        }
    }
}
