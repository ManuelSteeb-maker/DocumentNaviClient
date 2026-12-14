using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Razor.Services;

namespace RazorApp.Components.Tests.Support;

/// <summary>Provides explicit backend authorization decisions and a session token for component tests.</summary>
internal sealed class TestAuthorizationBackend : HttpMessageHandler, IUserAccessTokenProvider
{
    /// <summary>Roles granted by the backend, independently of any principal or token claims.</summary>
    internal HashSet<string> Roles { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Managed permissions granted by the backend.</summary>
    internal HashSet<string> Permissions { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Authorization routes actually requested, excluding cached lookups.</summary>
    internal ConcurrentQueue<string> Requests { get; } = new();

    /// <summary>Current server-side session token.</summary>
    internal string Token { get; set; } = "session-token";

    /// <summary>Registers a simulated HTTPS backend and scoped session token provider.</summary>
    internal static TestAuthorizationBackend Register(IServiceCollection services, string? role = null)
    {
        var backend = new TestAuthorizationBackend();
        if (role is not null)
            backend.Roles.Add(role);
        if (role == "admin")
            backend.Permissions.Add("DocumentReview");

        services.AddSingleton(backend);
        services.AddScoped<IUserAccessTokenProvider>(sp => sp.GetRequiredService<TestAuthorizationBackend>());
        services.ConfigureHttpClientDefaults(http =>
            http.ConfigureHttpClient(client => client.BaseAddress ??= new Uri("https://localhost/")));
        services.AddHttpClient("AuthenticatedClient")
            .ConfigureHttpClient(client => client.BaseAddress = new Uri("https://localhost/"))
            .ConfigurePrimaryHttpMessageHandler(() => backend);
        return backend;
    }

    /// <inheritdoc />
    public Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>(Token);

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var route = request.RequestUri!.AbsolutePath;
        if (!route.StartsWith("/api/CurrentUserAuthorization/", StringComparison.Ordinal))
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create<object?>(null) };

        Requests.Enqueue(route);
        if (request.Headers.Authorization?.Scheme != "Bearer" || request.Headers.Authorization.Parameter != Token)
            return new HttpResponseMessage(HttpStatusCode.Unauthorized);

        switch (route)
        {
            case "/api/CurrentUserAuthorization/check-role":
                var role = await request.Content!.ReadFromJsonAsync<CheckCurrentUserRoleRequestDto>(cancellationToken);
                return Decision(Roles.Contains(role!.Role));
            case "/api/CurrentUserAuthorization/check-permission":
                var permission = await request.Content!.ReadFromJsonAsync<CheckCurrentUserManagedPermissionRequestDto>(cancellationToken);
                return Decision(Permissions.Contains(permission!.Permission));
            case "/api/CurrentUserAuthorization/check-permission-by-resource-scope":
                return Decision(false);
            case "/api/CurrentUserAuthorization/check-summary":
                var summary = await request.Content!.ReadFromJsonAsync<CheckCurrentUserAuthorizationSummaryRequestDto>(cancellationToken);
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new CurrentUserAuthorizationSummaryResultDto(
                        (summary!.Roles ?? []).ToDictionary(name => name, Roles.Contains),
                        (summary.ManagedPermissions ?? []).ToDictionary(name => name, Permissions.Contains),
                        (summary.ResourcePermissions ?? []).ToDictionary(value => $"{value.Resource}:{value.Scope}", _ => false)))
                };
            default:
                throw new InvalidOperationException($"Unexpected authorization endpoint: {route}");
        }
    }

    private static HttpResponseMessage Decision(bool allowed) => new(HttpStatusCode.OK)
    {
        Content = JsonContent.Create(new CurrentUserAuthorizationCheckResultDto(allowed))
    };
}
