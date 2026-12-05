using DocumentNavi.Services.Administration;
using DocumentNavi.Services.Crm;
using DocumentNavi.Services.Documents;
using Microsoft.AspNetCore.Components;
using MudBlazor.Services;
using Razor.DependencyInjection;
using Razor.Helpers;

namespace DocumentNavi.ServiceExtensions;

/// <summary>
/// Extension methods for registering application services in the dependency injection container.
/// </summary>
public static class ServiceRegistration
{
    /// <summary>
    /// Registers all application services required for the Blazor application.
    /// Includes UI components, HTTP clients, authentication, and custom services.
    /// </summary>
    /// <param name="builder">The web application builder.</param>
    /// <returns>The web application builder for method chaining.</returns>
    public static WebApplicationBuilder AddAppServices(this WebApplicationBuilder builder)
    {
        // Register Blazor components and server-side rendering
        builder.Services.AddRazorComponents().AddInteractiveServerComponents();
        builder.Services.AddRazorComponentClientServices(builder.Configuration)
            .AddAutoMenu(options =>
            {
                options.PagesRootRelativePath = Path.Combine("Components", "Pages");
                options.ItemTranslationKeyPrefix = "Navigation.Menu.Items.";
                options.GroupTranslationKeyPrefix = "Navigation.Menu.Groups.";
            }); ;
        // Register MUD Blazor UI components
        builder.Services.AddMudServices();

        // Register custom application services
        //builder.Services.AddScoped<CurrentUserService>();
        builder.Services.AddAuthentication();
        builder.Services.AddAuthorization();
        builder.Services.AddScoped<AppState>();
        builder.Services.AddScoped<DocumentReviewQueueState>();
        builder.Services.AddScoped<DocumentWorkspaceContextState>();
        builder.Services.AddScoped<IDocumentReviewGraphQlClient, DocumentReviewGraphQlClient>();
        builder.Services.AddScoped<IDocumentReevaluationClient, DocumentReevaluationClient>();
        builder.Services.AddScoped<IAiCategoryProposalClient, AiCategoryProposalClient>();
        builder.Services.AddScoped<IAuthorizationManagementClient, AuthorizationManagementClient>();
        builder.Services.AddOptions<DocumentUploadOptions>()
            .Bind(builder.Configuration.GetSection("DocumentUpload"))
            .Validate(options => options.MaxFileSizeBytes > 0 && options.MaxFileCount is > 0 and <= 100
                && options.EffectiveExtensions.Length > 0, "Invalid document upload limits.")
            .ValidateOnStart();

        // Register component HTTP client
        builder.Services.AddScoped(sp =>
        {
            var nav = sp.GetRequiredService<NavigationManager>();
            return new HttpClient { BaseAddress = new Uri(nav.BaseUri) };
        });

        return builder;
    }
}
