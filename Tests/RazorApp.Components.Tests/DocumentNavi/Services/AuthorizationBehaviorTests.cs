using System.Security.Claims;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Razor.Configuration;
using Razor.Services;
using RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;
using RazorApp.Components.Tests.Support;

namespace RazorApp.Components.Tests.DocumentNavi.Services;

/// <summary>Verifies backend-authoritative authorization and cache behavior through the app's registered services.</summary>
public sealed class AuthorizationBehaviorTests
{
    /// <summary>Production roles come from the backend, even when principal claims disagree.</summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task ProductionRoles_UseBackendRatherThanPrincipalClaims(bool claimGranted, bool backendGranted)
    {
        await using var context = await DocumentsRazorTests.CreateContext();
        var backend = context.Services.GetRequiredService<TestAuthorizationBackend>();
        if (backendGranted) backend.Roles.Add("admin");
        var user = context.Services.GetRequiredService<CurrentUserService>();
        user.SetPrincipal(Principal(claimGranted ? "admin" : "viewer"));

        Assert.Equal(backendGranted, await user.IsInRole("admin"));
        Assert.Single(backend.Requests);
        Assert.False(user.IsDevelopmentAuthentication);
    }

    /// <summary>Development authentication uses configured local roles and policies without backend requests.</summary>
    [Fact]
    public async Task DevelopmentAuthentication_UsesConfiguredRolesAndPolicies()
    {
        await using var context = await DocumentsRazorTests.CreateContext();
        var backend = context.Services.GetRequiredService<TestAuthorizationBackend>();
        var user = context.Services.GetRequiredService<CurrentUserService>();
        await user.SetAuthenticatedAsync("dev-token", null, "developer", ["admin"], ["DocumentReview"], isDevelopmentAuthentication: true);

        Assert.True(await user.IsInRole("admin"));
        Assert.False(await user.IsInRole("other"));
        Assert.True(await user.HasPermission("DocumentReview"));
        Assert.False(await user.HasPermission("other"));
        Assert.Empty(backend.Requests);
    }

    /// <summary>Both grants and denials are cached for roles, permissions and summaries by default.</summary>
    [Theory]
    [InlineData("role", true)]
    [InlineData("role", false)]
    [InlineData("permission", true)]
    [InlineData("permission", false)]
    [InlineData("summary", true)]
    [InlineData("summary", false)]
    public async Task DefaultCache_ReusesBackendDecision(string kind, bool allowed)
    {
        await using var context = await DocumentsRazorTests.CreateContext();
        var backend = context.Services.GetRequiredService<TestAuthorizationBackend>();
        SetGrants(backend, allowed);
        var user = context.Services.GetRequiredService<CurrentUserService>();
        user.SetPrincipal(Principal("viewer"));
        Assert.Equal(TimeSpan.FromHours(1), context.Services.GetRequiredService<IOptions<AuthOptions>>().Value.AuthorizationCacheDuration);

        Assert.Equal(allowed, await CheckAsync(user, kind));
        SetGrants(backend, !allowed);
        Assert.Equal(allowed, await CheckAsync(user, kind));
        Assert.Single(backend.Requests);
    }

    /// <summary>Disabling the cache in this test scope makes repeated requests observe fresh backend decisions.</summary>
    [Theory]
    [InlineData("role")]
    [InlineData("permission")]
    [InlineData("summary")]
    public async Task DisabledCache_RequestsFreshDecision(string kind)
    {
        await using var context = await DocumentsRazorTests.CreateContext(configure: services =>
            services.PostConfigure<AuthOptions>(options => options.AuthorizationCacheDuration = TimeSpan.Zero));
        var backend = context.Services.GetRequiredService<TestAuthorizationBackend>();
        var user = context.Services.GetRequiredService<CurrentUserService>();
        user.SetPrincipal(Principal("admin"));

        Assert.False(await CheckAsync(user, kind));
        SetGrants(backend, true);
        Assert.True(await CheckAsync(user, kind));
        Assert.Equal(2, backend.Requests.Count);
    }

    /// <summary>An expired result is replaced by a new backend decision instead of being retained indefinitely.</summary>
    [Theory]
    [InlineData("role")]
    [InlineData("permission")]
    [InlineData("summary")]
    public async Task ExpiredCache_RequestsFreshDecision(string kind)
    {
        var duration = TimeSpan.FromMilliseconds(100);
        await using var context = await DocumentsRazorTests.CreateContext(configure: services =>
            services.PostConfigure<AuthOptions>(options => options.AuthorizationCacheDuration = duration));
        var backend = context.Services.GetRequiredService<TestAuthorizationBackend>();
        SetGrants(backend, true);
        var user = context.Services.GetRequiredService<CurrentUserService>();
        user.SetPrincipal(Principal("admin"));

        Assert.True(await CheckAsync(user, kind));
        SetGrants(backend, false);
        await Task.Delay(duration + TimeSpan.FromMilliseconds(50));

        Assert.False(await CheckAsync(user, kind));
        Assert.Equal(2, backend.Requests.Count);
    }

    /// <summary>Authentication transitions invalidate role, permission and summary decisions for the old identity.</summary>
    [Theory]
    [InlineData("identity")]
    [InlineData("tenant")]
    [InlineData("refresh")]
    [InlineData("logout")]
    public async Task AuthenticationChange_InvalidatesAllDecisions(string change)
    {
        await using var context = await DocumentsRazorTests.CreateContext();
        var backend = context.Services.GetRequiredService<TestAuthorizationBackend>();
        SetGrants(backend, true);
        var user = context.Services.GetRequiredService<CurrentUserService>();
        user.SetPrincipal(Principal("admin"));
        foreach (var kind in new[] { "role", "permission", "summary" })
            Assert.True(await CheckAsync(user, kind));
        Assert.Equal(3, backend.Requests.Count);
        var version = user.AuthorizationVersion;
        SetGrants(backend, false);

        switch (change)
        {
            case "identity":
                user.SetPrincipal(Principal("viewer", "another-user"));
                break;
            case "tenant":
                user.SetPrincipal(Principal("admin", tenant: "another-tenant"));
                break;
            case "refresh":
                backend.Token = "refreshed-session-token";
                await user.SetAuthenticatedAsync(backend.Token, null, "alice", ["admin"]);
                break;
            case "logout":
                await user.LogoutAsync();
                foreach (var kind in new[] { "role", "permission", "summary" })
                    Assert.False(await CheckAsync(user, kind));
                Assert.Equal(3, backend.Requests.Count);
                user.SetPrincipal(Principal("admin"));
                break;
        }

        Assert.True(user.AuthorizationVersion > version);
        foreach (var kind in new[] { "role", "permission", "summary" })
            Assert.False(await CheckAsync(user, kind));
        Assert.Equal(6, backend.Requests.Count);
    }

    /// <summary>Two app service scopes cannot reuse each other's authorization decisions.</summary>
    [Fact]
    public async Task SeparateScopes_DoNotShareCachedDecisions()
    {
        await using var context = await DocumentsRazorTests.CreateContext();
        var backend = context.Services.GetRequiredService<TestAuthorizationBackend>();
        backend.Roles.Add("admin");
        using var firstScope = context.Services.CreateScope();
        using var secondScope = context.Services.CreateScope();
        var first = firstScope.ServiceProvider.GetRequiredService<CurrentUserService>();
        var second = secondScope.ServiceProvider.GetRequiredService<CurrentUserService>();
        first.SetPrincipal(Principal("viewer"));
        second.SetPrincipal(Principal("viewer"));

        Assert.True(await first.IsInRole("admin"));
        backend.Roles.Clear();
        Assert.False(await second.IsInRole("admin"));
        Assert.True(await first.IsInRole("admin"));
        Assert.Equal(2, backend.Requests.Count);
    }

    private static ClaimsPrincipal Principal(string role, string name = "alice", string tenant = "tenant-a") =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.Name, name), new Claim(ClaimTypes.NameIdentifier, name),
            new Claim(ClaimTypes.Role, role), new Claim("tenant_id", tenant)], "test"));

    private static void SetGrants(TestAuthorizationBackend backend, bool allowed)
    {
        backend.Roles.Clear();
        backend.Permissions.Clear();
        if (!allowed) return;
        backend.Roles.Add("admin");
        backend.Permissions.Add("DocumentReview");
    }

    private static async Task<bool> CheckAsync(CurrentUserService user, string kind)
    {
        if (kind == "role") return await user.IsInRole("admin");
        if (kind == "permission") return await user.HasPermission("DocumentReview");
        var summary = await user.CheckSummaryAsync(roles: ["admin"], managedPermissions: ["DocumentReview"]);
        if (!user.IsAuthenticated)
        {
            Assert.Empty(summary.Roles);
            Assert.Empty(summary.ManagedPermissions);
            return false;
        }
        var role = Assert.Single(summary.Roles);
        var permission = Assert.Single(summary.ManagedPermissions);
        Assert.Equal("admin", role.Key);
        Assert.Equal("DocumentReview", permission.Key);
        Assert.Equal(role.Value, permission.Value);
        return role.Value;
    }
}
