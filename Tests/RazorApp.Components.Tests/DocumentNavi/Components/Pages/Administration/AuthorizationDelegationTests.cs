using System.Collections;
using System.Reflection;
using System.Text.Json;
using Bunit;
using DocumentNavi.Models.Administration.Authorization;
using DocumentNavi.Services.Administration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Moq;
using MudBlazor;
using Razor.Components.Shared;
using Razor.Cqrs;
using Razor.Grid;
using Razor.Http;
using Razor.Models;
using Razor.Services;
using AuthorizationPage = DocumentNavi.Components.Pages.Administration.PermissionManagement.AuthorizationManagement;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Administration;

/// <summary>Tests the authorization management delegation scope.</summary>
public sealed class AuthorizationDelegationTests
{
    /// <summary>Typing or receiving no search results does not load access; selecting a result loads it once.</summary>
    [Fact]
    public async Task UserSearch_LoadsAccessOnlyAfterSelectingAResult()
    {
        var client = CreateClient();
        var targetId = Guid.NewGuid().ToString();
        client.Setup(c => c.SearchUsersAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string query, int _, int _, CancellationToken _) => new KeycloakUserSearchResponseDto
            {
                Items = query == "ali" ? [new KeycloakUserSearchItemDto { Id = targetId, Username = "alice" }] : []
            });
        client.Setup(c => c.GetUserRolesAsync(targetId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        client.Setup(c => c.GetUserEffectivePermissionsAsync(targetId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        await using var context = await CreateContext(client, "viewer");
        var page = context.Render<AuthorizationPage>();
        var selector = page.FindComponent<UserIdentitySelector>();
        var username = selector.FindComponent<MudTextField<string>>();

        await page.InvokeAsync(() => username.Instance.ValueChanged.InvokeAsync("nobody"));
        selector.WaitForAssertion(() => Assert.NotEmpty(selector.FindAll("[data-testid='user-identity-selector-no-results']")));
        Assert.Empty(selector.FindAll("[data-testid='user-identity-selector-result-item']"));
        await page.InvokeAsync(() => Invoke(page.Instance, "ReloadRolePermissionDataAsync"));
        client.Verify(c => c.GetUserRolesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        client.Verify(c => c.GetUserRolesByUsernameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        client.Verify(c => c.GetUserEffectivePermissionsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        client.Verify(c => c.GetUserEffectivePermissionsByUsernameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);

        await page.InvokeAsync(() => username.Instance.ValueChanged.InvokeAsync("ali"));
        selector.WaitForAssertion(() => Assert.Single(selector.FindAll("[data-testid='user-identity-selector-result-item']")));
        client.Verify(c => c.GetUserRolesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        await selector.Find("[data-testid='user-identity-selector-result-item']").ClickAsync(new());

        client.Verify(c => c.GetUserRolesAsync(targetId, It.IsAny<CancellationToken>()), Times.Once);
        client.Verify(c => c.GetUserEffectivePermissionsAsync(targetId, It.IsAny<CancellationToken>()), Times.Once);
        client.Verify(c => c.GetUserRolesByUsernameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>A selected search result without a GUID is read by its actual username.</summary>
    [Fact]
    public async Task UserSearch_SelectedUsernameWithoutId_LoadsByUsername()
    {
        var client = CreateClient();
        client.Setup(c => c.SearchUsersAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new KeycloakUserSearchResponseDto { Items = [new KeycloakUserSearchItemDto { Username = "alice" }] });
        client.Setup(c => c.GetUserRolesByUsernameAsync("alice", It.IsAny<CancellationToken>())).ReturnsAsync([]);
        client.Setup(c => c.GetUserEffectivePermissionsByUsernameAsync("alice", It.IsAny<CancellationToken>())).ReturnsAsync([]);
        await using var context = await CreateContext(client, "viewer");
        var page = context.Render<AuthorizationPage>();
        var selector = page.FindComponent<UserIdentitySelector>();
        var username = selector.FindComponent<MudTextField<string>>();

        await page.InvokeAsync(() => username.Instance.ValueChanged.InvokeAsync("alice"));
        selector.WaitForAssertion(() => Assert.Single(selector.FindAll("[data-testid='user-identity-selector-result-item']")));
        client.Verify(c => c.GetUserRolesByUsernameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        await selector.Find("[data-testid='user-identity-selector-result-item']").ClickAsync(new());

        client.Verify(c => c.GetUserRolesByUsernameAsync("alice", It.IsAny<CancellationToken>()), Times.Once);
        client.Verify(c => c.GetUserEffectivePermissionsByUsernameAsync("alice", It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Editing a selected username cancels pending access and prevents stale rows from appearing.</summary>
    [Fact]
    public async Task UserSearch_EditingSelectionDiscardsPendingAccess()
    {
        var client = CreateClient();
        var targetId = Guid.NewGuid().ToString();
        var pendingRoles = new TaskCompletionSource<IReadOnlyList<KeycloakRoleDto>>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.Setup(c => c.SearchUsersAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new KeycloakUserSearchResponseDto { Items = [new KeycloakUserSearchItemDto { Id = targetId, Username = "alice" }] });
        client.Setup(c => c.GetUserRolesAsync(targetId, It.IsAny<CancellationToken>())).Returns(pendingRoles.Task);
        client.Setup(c => c.GetUserEffectivePermissionsAsync(targetId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        await using var context = await CreateContext(client, "viewer");
        var page = context.Render<AuthorizationPage>();
        var selector = page.FindComponent<UserIdentitySelector>();
        var username = selector.FindComponent<MudTextField<string>>();
        await page.InvokeAsync(() => username.Instance.ValueChanged.InvokeAsync("ali"));
        selector.WaitForAssertion(() => Assert.Single(selector.FindAll("[data-testid='user-identity-selector-result-item']")));

        var selection = selector.Find("[data-testid='user-identity-selector-result-item']").ClickAsync(new());
        page.WaitForAssertion(() => client.Verify(c => c.GetUserRolesAsync(targetId, It.IsAny<CancellationToken>()), Times.Once));
        await page.InvokeAsync(() => username.Instance.ValueChanged.InvokeAsync("another"));
        pendingRoles.SetResult([new KeycloakRoleDto { Name = "manager" }]);
        await selection;

        Assert.False(GetField<bool>(page.Instance, "isIdentityValid"));
        Assert.Empty(GetField<IReadOnlyList<KeycloakRoleDto>>(page.Instance, "userRoleAssignmentRows"));
        client.Verify(c => c.GetUserRolesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        client.Verify(c => c.GetUserRolesByUsernameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>Direct user-ID entry loads a valid ID and clears access for invalid input.</summary>
    [Fact]
    public async Task UserIdMode_LoadsValidIdAndClearsInvalidId()
    {
        var client = CreateClient();
        var targetId = Guid.NewGuid().ToString();
        client.Setup(c => c.GetUserRolesAsync(targetId, It.IsAny<CancellationToken>())).ReturnsAsync([new KeycloakRoleDto { Name = "manager" }]);
        client.Setup(c => c.GetUserEffectivePermissionsAsync(targetId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        await using var context = await CreateContext(client, "viewer");
        var page = context.Render<AuthorizationPage>();
        var selector = page.FindComponent<UserIdentitySelector>();
        var mode = selector.FindComponent<MudRadioGroup<UserAccessIdentityMode>>();
        await page.InvokeAsync(() => mode.Instance.ValueChanged.InvokeAsync(UserAccessIdentityMode.UserId));
        var input = selector.FindComponent<MudTextField<string>>();

        await page.InvokeAsync(() => input.Instance.ValueChanged.InvokeAsync(targetId));
        client.Verify(c => c.GetUserRolesAsync(targetId, It.IsAny<CancellationToken>()), Times.Once);
        client.Verify(c => c.GetUserEffectivePermissionsAsync(targetId, It.IsAny<CancellationToken>()), Times.Once);
        await page.InvokeAsync(() => input.Instance.ValueChanged.InvokeAsync("invalid"));
        Assert.False(GetField<bool>(page.Instance, "isIdentityValid"));
        Assert.Empty(GetField<IReadOnlyList<KeycloakRoleDto>>(page.Instance, "userRoleAssignmentRows"));
    }

    /// <summary>Target access uses the server-scoped role catalog and target permissions.</summary>
    [Fact]
    public async Task TargetAccess_UsesServiceScopedRolesAndPermissions()
    {
        var client = CreateClient();
        var targetId = Guid.NewGuid().ToString();
        client.Setup(c => c.GetUserRolesAsync(targetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new KeycloakRoleDto { Name = "manager" }]);
        client.Setup(c => c.GetUserEffectivePermissionsAsync(targetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new EffectiveKeycloakPermissionDto { Name = "read", IsEffective = true, Roles = ["manager"] }
            ]);
        await using var context = await CreateContext(client, "viewer");
        var page = context.Render<AuthorizationPage>();
        page.WaitForAssertion(() => Assert.Single(GetField<IReadOnlyList<KeycloakRoleDto>>(page.Instance, "rolePermissionRoles")));

        SetField(page.Instance, "accessUserIdText", targetId);
        SetField(page.Instance, "isIdentityValid", true);
        await page.InvokeAsync(() => Invoke(page.Instance, "LoadAssignedAccessAsync", CancellationToken.None));

        var roles = GetField<IReadOnlyList<KeycloakRoleDto>>(page.Instance, "userRoleAssignmentRows");
        var role = Assert.Single(roles);
        Assert.Equal("manager", role.Name);
        Assert.True(role.IsAssigned);
        var permissions = GetField<IEnumerable>(page.Instance, "userPermissionAssignmentRows").Cast<object>().ToArray();
        var permission = Assert.Single(permissions);
        Assert.Equal("read", permission.GetType().GetProperty("Name")!.GetValue(permission));
        Assert.Equal("manager", permission.GetType().GetProperty("Roles")!.GetValue(permission));
        client.Verify(c => c.GetRolesAsync(), Times.Once);
        client.Verify(c => c.GetPermissionsAsync(), Times.Once);
        client.Verify(c => c.GetUserRolesByUsernameAsync("alice", It.IsAny<CancellationToken>()), Times.Never);
        client.Verify(c => c.GetUserPermissionsByUsernameAsync("alice", It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>Only admins are presented with role management controls.</summary>
    [Theory]
    [InlineData("viewer", false)]
    [InlineData("admin", true)]
    public async Task RoleManagement_IsRestrictedToAdmins(string role, bool expected)
    {
        var client = CreateClient();
        await using var context = await CreateContext(client, role);
        var page = context.Render<AuthorizationPage>();
        page.WaitForAssertion(() => Assert.Single(GetField<IReadOnlyList<KeycloakRoleDto>>(page.Instance, "rolePermissionRoles")));

        Assert.Equal(expected, (bool)typeof(AuthorizationPage).GetProperty("CanManageRoles", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(page.Instance)!);
        Assert.Equal(expected, page.Markup.Contains("AuthorizationManagement.RolePermissions.Role", StringComparison.Ordinal));
    }

    /// <summary>Admins can see assigned and unassigned permissions for any catalog role.</summary>
    [Fact]
    public async Task RolePermissions_UsesCatalogRoleAssociations()
    {
        var client = CreateClient();
        client.Setup(c => c.GetPermissionsAsync()).ReturnsAsync([
            new KeycloakPermissionDto { Name = "read", Roles = ["other"] },
            new KeycloakPermissionDto { Name = "write", Roles = ["manager"] }
        ]);
        await using var context = await CreateContext(client, "admin");
        var page = context.Render<AuthorizationPage>();
        page.WaitForAssertion(() => Assert.Equal(2, GetField<IReadOnlyList<KeycloakPermissionDto>>(page.Instance, "rolePermissionAllPermissions").Count));
        SetField(page.Instance, "selectedRolePermissionName", "other");
        await page.InvokeAsync(() => Invoke(page.Instance, "LoadRolePermissionsForSelectedRoleAsync"));

        var rows = GetField<IEnumerable>(page.Instance, "rolePermissionRows").Cast<object>().ToArray();
        Assert.Equal(2, rows.Length);
        Assert.Equal("read", rows[0].GetType().GetProperty("Name")!.GetValue(rows[0]));
        Assert.Equal(true, rows[0].GetType().GetProperty("IsAssigned")!.GetValue(rows[0]));
        Assert.Equal("write", rows[1].GetType().GetProperty("Name")!.GetValue(rows[1]));
        Assert.Equal(false, rows[1].GetType().GetProperty("IsAssigned")!.GetValue(rows[1]));
    }

    /// <summary>Admins can change permission associations for roles they do not hold.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Admin_CanChangePermissionForOtherRole(bool assigned)
    {
        var client = CreateClient();
        client.Setup(c => c.GetRolesAsync()).ReturnsAsync([new KeycloakRoleDto { Name = "other" }]);
        client.Setup(c => c.GetPermissionsAsync()).ReturnsAsync([
            new KeycloakPermissionDto { Name = "read", Roles = assigned ? ["other"] : [] }
        ]);
        client.Setup(c => c.AssignRoleToPermissionAsync("read", "other")).Returns(Task.CompletedTask);
        client.Setup(c => c.UnassignRoleFromPermissionAsync("read", "other")).Returns(Task.CompletedTask);
        await using var context = await CreateContext(client, "admin");
        var page = context.Render<AuthorizationPage>();
        page.WaitForAssertion(() => Assert.Single(GetField<IReadOnlyList<KeycloakRoleDto>>(page.Instance, "rolePermissionRoles")));
        SetField(page.Instance, "selectedRolePermissionName", "other");
        await page.InvokeAsync(() => Invoke(page.Instance, "LoadRolePermissionsForSelectedRoleAsync"));
        var rows = typeof(AuthorizationPage).GetField("rolePermissionRows", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(page.Instance)!;
        SetField(page.Instance, "selectedRolePermissionRows", rows);

        await page.InvokeAsync(() => Invoke(page.Instance, assigned ? "UnassignSelectedRolePermissionsAsync" : "AssignSelectedRolePermissionsAsync"));

        client.Verify(c => c.AssignRoleToPermissionAsync("read", "other"), assigned ? Times.Never : Times.Once);
        client.Verify(c => c.UnassignRoleFromPermissionAsync("read", "other"), assigned ? Times.Once : Times.Never);
        client.Verify(c => c.SearchUsersAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>Missing scope data clears delegation rows and reports an error.</summary>
    [Fact]
    public async Task ScopeFailure_DoesNotExposeDelegationRows()
    {
        var client = CreateClient();
        client.Setup(c => c.GetRolesAsync()).ThrowsAsync(new HttpRequestException("scope unavailable"));
        await using var context = await CreateContext(client, "viewer");
        var page = context.Render<AuthorizationPage>();

        page.WaitForAssertion(() => Assert.NotNull(GetField<string?>(page.Instance, "userAccessError")));
        Assert.Empty(GetField<IReadOnlyList<KeycloakRoleDto>>(page.Instance, "rolePermissionRoles"));
        Assert.Empty(GetField<IReadOnlyList<KeycloakRoleDto>>(page.Instance, "userRoleAssignmentRows"));
    }

    /// <summary>Only roles in the acting user's scope can be assigned or unassigned.</summary>
    [Theory]
    [InlineData("manager", false, true)]
    [InlineData("manager", true, true)]
    [InlineData("secret", false, false)]
    [InlineData("secret", true, false)]
    public async Task ApplyRoles_RejectsOutOfScopeSelections(string role, bool assigned, bool permitted)
    {
        var client = CreateClient();
        var targetId = Guid.NewGuid();
        client.Setup(c => c.AssignUserRoleAsync(It.IsAny<AssignUserRoleDto>())).Returns(Task.CompletedTask);
        client.Setup(c => c.UnassignUserRoleAsync(It.IsAny<UnassignUserRoleDto>())).Returns(Task.CompletedTask);
        client.Setup(c => c.GetUserRolesAsync(targetId.ToString(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        client.Setup(c => c.GetUserEffectivePermissionsAsync(targetId.ToString(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        await using var context = await CreateContext(client, "viewer");
        var page = context.Render<AuthorizationPage>();
        page.WaitForAssertion(() => Assert.Single(GetField<IReadOnlyList<KeycloakRoleDto>>(page.Instance, "rolePermissionRoles")));
        SetField(page.Instance, "accessUserIdText", targetId.ToString());
        SetField(page.Instance, "isIdentityValid", true);
        SetField(page.Instance, "selectedUserAccessRoles", new List<KeycloakRoleDto> { new() { Name = role, IsAssigned = assigned } });

        await page.InvokeAsync(() => Invoke(page.Instance, "ApplySelectedRolesAsync"));

        client.Verify(c => c.AssignUserRoleAsync(It.Is<AssignUserRoleDto>(dto => dto.RoleName == role && dto.UserId == targetId)),
            permitted && !assigned ? Times.Once : Times.Never);
        client.Verify(c => c.UnassignUserRoleAsync(It.Is<UnassignUserRoleDto>(dto => dto.RoleName == role && dto.UserId == targetId)),
            permitted && assigned ? Times.Once : Times.Never);
    }

    /// <summary>Admins can delegate roles returned by the catalog even if they do not hold them.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Admin_CanAssignAndRemoveOtherRoles(bool assigned)
    {
        var client = CreateClient();
        var targetId = Guid.NewGuid();
        client.Setup(c => c.GetRolesAsync()).ReturnsAsync([new KeycloakRoleDto { Name = "admin" }, new KeycloakRoleDto { Name = "other" }]);
        client.Setup(c => c.AssignUserRoleAsync(It.IsAny<AssignUserRoleDto>())).Returns(Task.CompletedTask);
        client.Setup(c => c.UnassignUserRoleAsync(It.IsAny<UnassignUserRoleDto>())).Returns(Task.CompletedTask);
        client.Setup(c => c.GetUserRolesAsync(targetId.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(assigned ? [new KeycloakRoleDto { Name = "other" }] : []);
        client.Setup(c => c.GetUserEffectivePermissionsAsync(targetId.ToString(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        await using var context = await CreateContext(client, "admin");
        var page = context.Render<AuthorizationPage>();
        page.WaitForAssertion(() => Assert.Equal(2, GetField<IReadOnlyList<KeycloakRoleDto>>(page.Instance, "rolePermissionRoles").Count));
        SetField(page.Instance, "accessUserIdText", targetId.ToString());
        SetField(page.Instance, "isIdentityValid", true);
        await page.InvokeAsync(() => Invoke(page.Instance, "LoadAssignedAccessAsync", CancellationToken.None));
        var other = Assert.Single(GetField<IReadOnlyList<KeycloakRoleDto>>(page.Instance, "userRoleAssignmentRows"), role => role.Name == "other");
        Assert.Equal(assigned, other.IsAssigned);
        SetField(page.Instance, "selectedUserAccessRoles", new List<KeycloakRoleDto> { other });

        await page.InvokeAsync(() => Invoke(page.Instance, "ApplySelectedRolesAsync"));

        client.Verify(c => c.AssignUserRoleAsync(It.Is<AssignUserRoleDto>(dto => dto.RoleName == "other" && dto.UserId == targetId)), assigned ? Times.Never : Times.Once);
        client.Verify(c => c.UnassignUserRoleAsync(It.Is<UnassignUserRoleDto>(dto => dto.RoleName == "other" && dto.UserId == targetId)), assigned ? Times.Once : Times.Never);
        client.Verify(c => c.GetUserRolesByUsernameAsync("alice", It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>Creates an invite through the service using the chosen or configured expiry.</summary>
    [Theory]
    [InlineData(null, 0)]
    [InlineData(3, 3)]
    public async Task CreateTenantInvite_UsesServiceAndDisplaysCode(int? days, int expectedDays)
    {
        var provider = new InviteProvider();
        await using var context = await CreateContext(CreateClient(), "viewer", provider);
        var page = context.Render<AuthorizationPage>();
        if (days.HasValue)
            SetField(page.Instance, "inviteExpirationDays", days.Value);

        await page.InvokeAsync(() => Invoke(page.Instance, "CreateTenantInviteAsync"));

        Assert.Equal("api/TenantRegistration/invite", provider.Endpoint);
        Assert.Equal(HttpMethod.Post, provider.Method);
        Assert.Equal(expectedDays, provider.Body!.GetType().GetProperty("ExpiresInDays")!.GetValue(provider.Body));
        Assert.Contains("INVITE-123", page.Markup);
        var invite = GetField<object>(page.Instance, "tenantInvite");
        Assert.Equal(DateTimeOffset.Parse("2027-01-15T12:00:00Z"), invite.GetType().GetProperty("ExpiresAt")!.GetValue(invite));
    }

    /// <summary>A service denial is shown without displaying an invite.</summary>
    [Fact]
    public async Task CreateTenantInvite_WhenNotOwner_ShowsAuthorizationError()
    {
        var provider = new InviteProvider();
        await using var context = await CreateContext(CreateClient(), "viewer", provider);
        var notifier = context.Services.GetRequiredService<IApiExceptionNotifier>();
        provider.RespondAsync = async () =>
        {
            await notifier.NotifyAsync(new ApiExceptionNotification("api/TenantRegistration/invite", HttpMethod.Post,
                new ApiErrorResponse("forbidden", "Forbidden", 403, "trace")));
            return null;
        };
        var page = context.Render<AuthorizationPage>();

        await page.InvokeAsync(() => Invoke(page.Instance, "CreateTenantInviteAsync"));

        Assert.Equal(context.Services.GetRequiredService<LanguageService>().T("AuthorizationManagement.AuthorizationDenied"), GetField<string>(page.Instance, "inviteError"));
        Assert.Null(GetField<object?>(page.Instance, "tenantInvite"));
    }

    /// <summary>Missing responses and invalid expiry values do not create a success result.</summary>
    [Fact]
    public async Task CreateTenantInvite_InvalidExpiryAndMissingResponse_AreNotSuccessful()
    {
        var provider = new InviteProvider { RespondAsync = () => Task.FromResult<string?>(null) };
        await using var context = await CreateContext(CreateClient(), "viewer", provider);
        var page = context.Render<AuthorizationPage>();
        SetField(page.Instance, "inviteExpirationDays", -1);
        await page.InvokeAsync(() => Invoke(page.Instance, "CreateTenantInviteAsync"));
        Assert.Null(provider.Endpoint);
        SetField(page.Instance, "inviteExpirationDays", 1);

        await page.InvokeAsync(() => Invoke(page.Instance, "CreateTenantInviteAsync"));

        Assert.NotNull(GetField<string?>(page.Instance, "inviteError"));
        Assert.Null(GetField<object?>(page.Instance, "tenantInvite"));
    }

    /// <summary>Changing users clears invite codes and ignores in-flight responses.</summary>
    [Fact]
    public async Task CreateTenantInvite_AfterLogout_DoesNotExposeOldResponse()
    {
        var response = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new InviteProvider { RespondAsync = () => response.Task };
        await using var context = await CreateContext(CreateClient(), "viewer", provider);
        var page = context.Render<AuthorizationPage>();
        var request = page.InvokeAsync(() => Invoke(page.Instance, "CreateTenantInviteAsync"));
        page.WaitForAssertion(() => Assert.True(GetField<bool>(page.Instance, "isInviteBusy")));
        await page.InvokeAsync(() => context.Services.GetRequiredService<CurrentUserService>().LogoutAsync());
        response.SetResult("{\"code\":\"OLD-INVITE\",\"expiresAt\":\"2027-01-15T12:00:00Z\"}");
        await request;

        Assert.Null(GetField<object?>(page.Instance, "tenantInvite"));
        Assert.DoesNotContain("OLD-INVITE", page.Markup);
    }

    private static Mock<IAuthorizationManagementClient> CreateClient()
    {
        var client = new Mock<IAuthorizationManagementClient>();
        client.Setup(c => c.GetRolesAsync())
            .ReturnsAsync([new KeycloakRoleDto { Name = "manager" }]);
        client.Setup(c => c.GetPermissionsAsync())
            .ReturnsAsync([new KeycloakPermissionDto { Name = "read", Resource = "documents", Scope = "read", Roles = ["manager"] }]);
        return client;
    }

    private static async Task<BunitContext> CreateContext(Mock<IAuthorizationManagementClient> client, string role, ICqrsDataProvider? provider = null)
    {
        var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var builder = WebApplication.CreateBuilder();
        global::DocumentNavi.ServiceExtensions.ServiceRegistration.AddAppServices(builder);
        foreach (var descriptor in builder.Services)
        {
            if (descriptor.ServiceType != typeof(IJSRuntime) && descriptor.ServiceType != typeof(NavigationManager))
                context.Services.Add(descriptor);
        }
        context.Services.AddSingleton(client.Object);
        var backend = global::RazorApp.Components.Tests.Support.TestAuthorizationBackend.Register(context.Services, role);
        if (provider is not null)
            context.Services.AddSingleton(provider);
        await context.Services.GetRequiredService<CurrentUserService>().SetAuthenticatedAsync(backend.Token, null, "alice", [role]);
        return context;
    }

    private static T GetField<T>(AuthorizationPage page, string name) =>
        (T)typeof(AuthorizationPage).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(page)!;

    private static void SetField(AuthorizationPage page, string name, object value) =>
        typeof(AuthorizationPage).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(page, value);

    private static Task Invoke(AuthorizationPage page, string method, params object[] args) =>
        (Task)typeof(AuthorizationPage).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(page, args)!;

    private sealed class InviteProvider : ICqrsDataProvider
    {
        public string? Endpoint { get; private set; }
        public HttpMethod? Method { get; private set; }
        public object? Body { get; private set; }
        public Func<Task<string?>> RespondAsync { get; set; } = () => Task.FromResult<string?>("{\"code\":\"INVITE-123\",\"expiresAt\":\"2027-01-15T12:00:00Z\"}");

        public async Task<TResponse?> SendAsync<TResponse>(string endpoint, HttpMethod method, object? body = null,
            IReadOnlyDictionary<string, string?>? queryParameters = null, CancellationToken cancellationToken = default)
        {
            Endpoint = endpoint;
            Method = method;
            Body = body;
            var response = await RespondAsync();
            return response is null ? default : JsonSerializer.Deserialize<TResponse>(response, JsonSerializerOptions.Web);
        }

        public Task<GridResponse<T>> SendGridAsync<T>(string endpoint, HttpMethod method, object? body = null,
            IReadOnlyDictionary<string, string?>? queryParameters = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
