using DocumentNavi.Services.Administration;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Razor.Components.GenericGrid;
using Razor.Cqrs;
using Razor.Http;
using Razor.Models;
using DocumentNavi.Models.Administration.Authorization;

namespace DocumentNavi.Components.Pages.Administration.PermissionManagement;

/// <summary>
/// Administration page for authorization mappings, roles, permissions, and user access assignments.
/// </summary>
public partial class AuthorizationManagement
{
    private bool disposed;
    private bool isUserAccessBusy;
    private bool isAssignedAccessBusy;
    private bool isRolePermissionBusy;
    private bool isAuthTestBusy;
    private bool isInviteBusy;
    private int? inviteExpirationDays;
    private string? inviteError;
    private TenantInviteResponse? tenantInvite;
    private int inviteIdentityVersion;

    private string? userAccessError;
    private string? accessUsername;
    private string? accessUserIdText;
    private UserAccessIdentityMode accessIdentityMode;
    private bool hasSelectedAccessUser;
    private bool isIdentityValid;
    private string? identityValidationMessage;
    private string? rolePermissionError;
    private string? selectedRolePermissionName;
    private string? authTestError;
    private string? authTestUsername;
    private string? authTestUserIdText;
    private bool authTestIdentityValid;
    private string? authTestIdentityValidationMessage;
    private string? selectedAuthTestRoleName;
    private string? selectedAuthTestPermissionName;
    private string? authTestResource;
    private string? authTestScope;

    private IReadOnlyList<KeycloakRoleDto> selectedUserAccessRoles = [];
    private int roleSelectionVersion;
    private IReadOnlyList<KeycloakRoleDto> assignedRoles = [];
    private IReadOnlyList<EffectiveKeycloakPermissionDto> effectivePermissions = [];
    private IReadOnlyList<KeycloakRoleDto> userRoleAssignmentRows = [];
    private IReadOnlyList<UserPermissionAssignmentRow> userPermissionAssignmentRows = [];
    private IReadOnlyList<KeycloakRoleDto> rolePermissionRoles = [];
    private IReadOnlyList<KeycloakPermissionDto> rolePermissionAllPermissions = [];
    private int scopeVersion;
    private IReadOnlyList<RolePermissionAssignmentRow> rolePermissionRows = [];
    private IReadOnlyList<RolePermissionAssignmentRow> selectedRolePermissionRows = [];
    private int rolePermissionSelectionVersion;
    private IReadOnlyList<AuthorizationTestRow> authTestRows = [];

    private readonly object requestSync = new();
    private readonly HashSet<string> trackedRequestEndpoints = [];
    private readonly Dictionary<string, ApiErrorResponse> trackedRequestErrors = [];

    private CancellationTokenSource assignedAccessCts = new();

    [Inject] private IAuthorizationManagementClient AuthorizationClient { get; set; } = default!;
    [Inject] private ICqrsDataProvider CqrsDataProvider { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private IDialogService Dialogs { get; set; } = default!;
    [Inject] private IApiExceptionNotifier ApiErrors { get; set; } = default!;

    private bool CanManageAuthorization => CurrentUser.IsAuthenticated;
    private bool CanManageRoles { get; set; }

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        CanManageRoles = CanManageAuthorization && await CurrentUser.IsInRole("admin");
        if (ServerDevMode.IsServerDevMode)
        {
            return;
        }

        LanguageService.OnChange += RefreshPage;
        CurrentUser.OnChange += OnCurrentUserChanged;
        ApiErrors.ExceptionCaptured += CaptureApiErrorAsync;
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || !CanManageAuthorization || ServerDevMode.IsServerDevMode)
            return; 

        await ReloadRolePermissionDataAsync();
    }

    private async Task CreateTenantInviteAsync()
    {
        if (!CanManageAuthorization || isInviteBusy || inviteExpirationDays is <= 0)
            return;

        var version = inviteIdentityVersion;
        isInviteBusy = true;
        inviteError = null;
        try
        {
            var invite = await ExecuteAsync<TenantInviteResponse?>(
                "api/TenantRegistration/invite",
                () => CqrsDataProvider.SendAsync<TenantInviteResponse>(
                    "api/TenantRegistration/invite", HttpMethod.Post,
                    body: new { ExpiresInDays = inviteExpirationDays ?? 0 }));
            if (version != inviteIdentityVersion || disposed)
                return;
            if (invite is null || string.IsNullOrWhiteSpace(invite.Code) || invite.ExpiresAt == default)
                throw new InvalidOperationException("The invite response is incomplete.");

            tenantInvite = invite;
        }
        catch (AuthorizationRequestException ex)
        {
            if (version != inviteIdentityVersion || disposed)
                return;
            inviteError = ex.Error.Status is 401 or 403
                ? LanguageService.T("AuthorizationManagement.AuthorizationDenied")
                : BuildApiErrorMessage(ex.Error);
        }
        catch (Exception)
        {
            if (version != inviteIdentityVersion || disposed)
                return;
            inviteError = LanguageService.T("AuthorizationManagement.Errors.Generic");
        }
        finally
        {
            if (!disposed)
            {
                isInviteBusy = false;
                await InvokeAsync(StateHasChanged);
            }
        }
    }

    private Task OnUsernameChanged(string? value)
    {
        var previousUsername = accessUsername?.Trim();
        var nextUsername = value?.Trim();

        accessUsername = value;

        if (string.Equals(previousUsername, nextUsername, StringComparison.Ordinal))
            return Task.CompletedTask;

        ClearCurrentIdentitySelection();
        return Task.CompletedTask;
    }

    private Task OnAccessIdentityModeChanged(UserAccessIdentityMode mode)
    {
        accessIdentityMode = mode;
        accessUsername = null;
        ClearCurrentIdentitySelection();
        return Task.CompletedTask;
    }

    private Task OnUserIdChanged(string? value)
    {
        var previousUserId = accessUserIdText?.Trim();
        accessUserIdText = value;

        if (accessIdentityMode != UserAccessIdentityMode.UserId ||
            string.Equals(previousUserId, value?.Trim(), StringComparison.Ordinal))
            return Task.CompletedTask;

        isIdentityValid = Guid.TryParse(value, out _);
        if (!isIdentityValid)
        {
            ClearAssignedAccessState();
            return Task.CompletedTask;
        }

        return RefreshAssignedAccessForCurrentIdentityAsync();
    }

    private Task OnAccessUserSelectedAsync(UserIdentityOption user)
    {
        accessUsername = user.Username;
        accessUserIdText = Guid.TryParse(user.Id, out _) ? user.Id : null;
        hasSelectedAccessUser = !string.IsNullOrWhiteSpace(accessUserIdText) || !string.IsNullOrWhiteSpace(accessUsername);
        isIdentityValid = hasSelectedAccessUser;
        return RefreshAssignedAccessForCurrentIdentityAsync();
    }

    private Task OnIdentityValidChanged(bool value)
    {
        isIdentityValid = value && (accessIdentityMode == UserAccessIdentityMode.UserId || hasSelectedAccessUser);
        if (!isIdentityValid)
            ClearAssignedAccessState();

        return Task.CompletedTask;
    }

    private Task OnValidationMessageChanged(string? value)
    {
        identityValidationMessage = value;
        return Task.CompletedTask;
    }

    private void ClearCurrentIdentitySelection()
    {
        accessUserIdText = null;
        hasSelectedAccessUser = false;
        isIdentityValid = false;
        identityValidationMessage = null;
        ClearAssignedAccessState();
    }

    private void ClearAssignedAccessState()
    {
        assignedAccessCts.Cancel();
        isAssignedAccessBusy = false;
        assignedRoles = [];
        effectivePermissions = [];
        userRoleAssignmentRows = [];
        userPermissionAssignmentRows = [];
        ResetUserAccessSelections();
    }

    private void SyncSelectionsWithAssignedAccess() => ResetUserAccessSelections();

    private void ResetUserAccessSelections()
    {
        selectedUserAccessRoles = [];
        roleSelectionVersion++;
    }

    private void OnSelectedUserAccessRolesChanged(IReadOnlyList<KeycloakRoleDto> value) =>
        selectedUserAccessRoles = value;

    private Task OnRoleRowClickedAsync(KeycloakRoleDto role)
    {
        var roleName = role.Name?.Trim();
        if (string.IsNullOrWhiteSpace(roleName) || isAssignedAccessBusy)
            return Task.CompletedTask;

        return ShowRolePermissionsDialogAsync(roleName);
    }

    private async Task ShowRolePermissionsDialogAsync(string roleName)
    {
        try
        {
            var rolePermissions = rolePermissionAllPermissions
                .Where(permission => permission.Roles.Contains(roleName, StringComparer.OrdinalIgnoreCase))
                .ToArray();

            var dialog = await Dialogs.ShowAsync<RolePermissionsDialog>(
                $"{LanguageService.T("AuthorizationManagement.Tabs.Permissions")}: {roleName}",
                new DialogParameters
                {
                    [nameof(RolePermissionsDialog.RoleName)] = roleName,
                    [nameof(RolePermissionsDialog.Permissions)] = rolePermissions
                },
                new DialogOptions
                {
                    MaxWidth = MaxWidth.Large,
                    FullWidth = true,
                    CloseOnEscapeKey = true
                });

            await dialog.Result;
        }
        catch (OperationCanceledException)
        {
        }
        catch (AuthorizationRequestException ex)
        {
            userAccessError = BuildApiErrorMessage(ex.Error);
            Snackbar.Add(userAccessError, Severity.Error);
        }
        catch
        {
            userAccessError = LanguageService.T("AuthorizationManagement.Errors.Generic");
            Snackbar.Add(userAccessError, Severity.Error);
        }
    }

    private void BuildUserRoleAssignmentRows(IReadOnlyList<KeycloakRoleDto> availableRoles)
    {
        var assignedRoleNames = assignedRoles
            .Select(role => role.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToHashSet(StringComparer.Ordinal);

        userRoleAssignmentRows =
        [
            .. availableRoles.Select(role => new KeycloakRoleDto
            {
                Name = role.Name,
                Description = role.Description,
                IsAssigned = assignedRoleNames.Contains(role.Name)
            })
        ];
    }

    private void BuildUserPermissionAssignmentRows(IReadOnlyList<EffectiveKeycloakPermissionDto> permissions)
    {
        userPermissionAssignmentRows =
        [
            .. permissions
                .Where(permission => permission.IsEffective)
                .Select(permission => new UserPermissionAssignmentRow
                {
                    Name = permission.Name,
                    Roles = string.Join(", ", permission.Roles),
                    IsAssigned = permission.IsEffective
                })
        ];
    }

    private async Task OnSelectedRolePermissionChanged(string? roleName)
    {
        selectedRolePermissionName = roleName;
        rolePermissionError = null;
        ResetRolePermissionSelections();

        if (string.IsNullOrWhiteSpace(selectedRolePermissionName))
        {
            rolePermissionRows = [];
            await InvokeAsync(StateHasChanged);
            return;
        }

        await LoadRolePermissionsForSelectedRoleAsync();
    }

    private void OnSelectedRolePermissionRowsChanged(IReadOnlyList<RolePermissionAssignmentRow> rows) =>
        selectedRolePermissionRows = rows;

    private bool CanAssignSelectedRolePermissions() =>
        CanManageRoles
        && !isRolePermissionBusy
        && !string.IsNullOrWhiteSpace(selectedRolePermissionName)
        && selectedRolePermissionRows.Any(row => !row.IsAssigned);

    private bool CanUnassignSelectedRolePermissions() =>
        CanManageRoles
        && !isRolePermissionBusy
        && !string.IsNullOrWhiteSpace(selectedRolePermissionName)
        && selectedRolePermissionRows.Any(row => row.IsAssigned);

    private Task AssignSelectedRolePermissionsAsync() => ApplyRolePermissionsAsync(false);

    private Task UnassignSelectedRolePermissionsAsync() => ApplyRolePermissionsAsync(true);

    private async Task ApplyRolePermissionsAsync(bool unassign)
    {
        var permissionNames = selectedRolePermissionRows
            .Where(row => row.IsAssigned == unassign)
            .Select(row => row.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (!CanManageRoles || permissionNames.Length == 0 || string.IsNullOrWhiteSpace(selectedRolePermissionName)
            || !rolePermissionRoles.Any(role => string.Equals(role.Name, selectedRolePermissionName, StringComparison.Ordinal))
            || permissionNames.Any(name => !rolePermissionRows.Any(permission => permission.IsAssigned == unassign && string.Equals(permission.Name, name, StringComparison.Ordinal))))
        {
            Snackbar.Add(LanguageService.T("AuthorizationManagement.UserAccess.RoleAction.NoMatchingItems"), Severity.Info);
            return;
        }

        isRolePermissionBusy = true;
        rolePermissionError = null;
        var version = scopeVersion;

        try
        {
            foreach (var permissionName in permissionNames)
            {
                if (version != scopeVersion || !CanManageRoles)
                    return;
                var encodedPermissionName = Uri.EscapeDataString(permissionName);
                var encodedRoleName = Uri.EscapeDataString(selectedRolePermissionName);
                var endpoint = $"api/KeycloakAuthorizationManagement/permissions/{encodedPermissionName}/roles/{encodedRoleName}";

                await ExecuteAsync(
                    endpoint,
                    () => unassign
                        ? AuthorizationClient.UnassignRoleFromPermissionAsync(permissionName, selectedRolePermissionName)
                        : AuthorizationClient.AssignRoleToPermissionAsync(permissionName, selectedRolePermissionName));
            }

            var messageKey = unassign ? "AuthorizationManagement.RolePermissions.SuccessUnassigned" : "AuthorizationManagement.RolePermissions.SuccessAssigned";
            Snackbar.Add($"{LanguageService.T(messageKey)} ({permissionNames.Length})", Severity.Success);
            await ReloadRolePermissionDataAsync();
        }
        catch (AuthorizationRequestException ex)
        {
            rolePermissionError = BuildApiErrorMessage(ex.Error);
            Snackbar.Add(rolePermissionError, Severity.Error);
        }
        catch
        {
            rolePermissionError = LanguageService.T("AuthorizationManagement.Errors.Generic");
            Snackbar.Add(rolePermissionError, Severity.Error);
        }
        finally
        {
            isRolePermissionBusy = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task ReloadRolePermissionDataAsync()
    {
        var version = ++scopeVersion;
        assignedAccessCts.Cancel();
        ClearAssignedAccessState();
        rolePermissionRoles = [];
        rolePermissionAllPermissions = [];
        rolePermissionRows = [];
        isRolePermissionBusy = true;
        rolePermissionError = null;
        userAccessError = null;

        try
        {
            var roles = await AuthorizationClient.GetRolesAsync();
            var permissions = await AuthorizationClient.GetPermissionsAsync();
            if (version != scopeVersion || disposed)
                return;

            rolePermissionRoles = roles
                .Where(role => !string.IsNullOrWhiteSpace(role.Name))
                .OrderBy(role => role.Name, StringComparer.Ordinal)
                .ToArray();
            rolePermissionAllPermissions = permissions
                .Where(permission => !string.IsNullOrWhiteSpace(permission.Name))
                .OrderBy(permission => permission.Name, StringComparer.Ordinal)
                .ToArray();

            if (!rolePermissionRoles.Any(role => string.Equals(role.Name, selectedRolePermissionName, StringComparison.Ordinal)))
                selectedRolePermissionName = null;

            if (!string.IsNullOrWhiteSpace(selectedRolePermissionName))
                await LoadRolePermissionsForSelectedRoleAsync();
            if (isIdentityValid)
                await RefreshAssignedAccessForCurrentIdentityAsync();
        }
        catch (AuthorizationRequestException ex)
        {
            if (version != scopeVersion || disposed)
                return;
            rolePermissionError = BuildApiErrorMessage(ex.Error);
            userAccessError = rolePermissionError;
            Snackbar.Add(rolePermissionError, Severity.Error);
        }
        catch(Exception ex)
        {
            if (version != scopeVersion || disposed)
                return;
            rolePermissionError = LanguageService.T("AuthorizationManagement.Errors.Generic");
            userAccessError = rolePermissionError;
            Snackbar.Add(rolePermissionError, Severity.Error);
        }
        finally
        {
            if (version == scopeVersion && !disposed)
            {
                isRolePermissionBusy = false;
                await InvokeAsync(StateHasChanged);
            }
        }
    }

    private Task LoadRolePermissionsForSelectedRoleAsync()
    {
        rolePermissionRows =
        [
            .. rolePermissionAllPermissions.Select(permission => new RolePermissionAssignmentRow
            {
                Name = permission.Name,
                Resource = permission.Resource,
                Scope = permission.Scope,
                IsAssigned = permission.Roles.Contains(selectedRolePermissionName, StringComparer.OrdinalIgnoreCase)
            })
        ];
        ResetRolePermissionSelections();
        return Task.CompletedTask;
    }

    private void ResetRolePermissionSelections()
    {
        selectedRolePermissionRows = [];
        rolePermissionSelectionVersion++;
    }

    private Task RunTestPermissionAttributeAsync() => RunAuthorizationTestAsync(
        "AuthorizationManagement.AuthTests.TestPermissionAttribute",
        "api/Test/TestPermissionAttribute",
        cancellationToken => AuthorizationClient.TestPermissionAttributeAsync(cancellationToken));

    private Task RunTestPermissionUserAsync() => RunAuthorizationTestAsync(
        "AuthorizationManagement.AuthTests.TestPermissionUser",
        "api/Test/TestPermissionUserWithResuceAndScope",
        cancellationToken => AuthorizationClient.TestPermissionUserAsync(cancellationToken));

    private Task RunTestPermissionUserWithPermissionAsync() => RunAuthorizationTestAsync(
        "AuthorizationManagement.AuthTests.TestPermissionUserWithPermission",
        "api/Test/TestPermissionUserWithPermission",
        cancellationToken => AuthorizationClient.TestPermissionUserWithPermissionAsync(cancellationToken));

    private Task RunTestPermissionRoleAttributeAsync() => RunAuthorizationTestAsync(
        "AuthorizationManagement.AuthTests.TestPermissionRoleAttribute",
        "api/Test/TestPermissionRoleAttribute",
        cancellationToken => AuthorizationClient.TestPermissionRoleAttributeAsync(cancellationToken));

    private Task RunTestPermissionRoleAsync() => RunAuthorizationTestAsync(
        "AuthorizationManagement.AuthTests.TestPermissionRole",
        "api/Test/TestPermissionRole",
        cancellationToken => AuthorizationClient.TestPermissionRoleAsync(cancellationToken));

    private Task OnAuthTestUsernameChanged(string? value)
    {
        var previousUsername = authTestUsername?.Trim();
        var nextUsername = value?.Trim();

        authTestUsername = value;

        if (string.Equals(previousUsername, nextUsername, StringComparison.Ordinal))
            return Task.CompletedTask;

        ClearTargetUserAuthTestIdentity();
        authTestUsername = value;
        return Task.CompletedTask;
    }

    private Task OnAuthTestUserIdChanged(string? value)
    {
        authTestUserIdText = value;
        return Task.CompletedTask;
    }

    private Task OnAuthTestIdentityValidChanged(bool value)
    {
        authTestIdentityValid = value;
        return Task.CompletedTask;
    }

    private Task OnAuthTestValidationMessageChanged(string? value)
    {
        authTestIdentityValidationMessage = value;
        return Task.CompletedTask;
    }

    private Task OnSelectedAuthTestRoleNameChanged(string? value)
    {
        selectedAuthTestRoleName = value;
        return Task.CompletedTask;
    }

    private Task OnSelectedAuthTestPermissionNameChanged(string? value)
    {
        selectedAuthTestPermissionName = value;
        return Task.CompletedTask;
    }

    private Task OnAuthTestResourceChanged(string? value)
    {
        authTestResource = value;
        return Task.CompletedTask;
    }

    private Task OnAuthTestScopeChanged(string? value)
    {
        authTestScope = value;
        return Task.CompletedTask;
    }

    private bool CanRunTargetUserRoleTest() =>
        CanManageRoles
        && !isAuthTestBusy
        && TryBuildAuthTestIdentity(showError: false) is not null
        && rolePermissionRoles.Any(role => string.Equals(role.Name, selectedAuthTestRoleName, StringComparison.Ordinal));

    private bool CanRunTargetUserPermissionNameTest() =>
        CanManageRoles
        && !isAuthTestBusy
        && TryBuildAuthTestIdentity(showError: false) is not null
        && rolePermissionAllPermissions.Any(permission => string.Equals(permission.Name, selectedAuthTestPermissionName, StringComparison.Ordinal));

    private bool CanRunTargetUserResourceScopeTest() =>
        CanManageRoles
        && !isAuthTestBusy
        && TryBuildAuthTestIdentity(showError: false) is not null
        && rolePermissionAllPermissions.Any(permission =>
            string.Equals(permission.Resource, authTestResource?.Trim(), StringComparison.Ordinal)
            && string.Equals(permission.Scope, authTestScope?.Trim(), StringComparison.Ordinal));

    private Task RunTargetUserRoleTestAsync()
    {
        var identity = TryBuildAuthTestIdentity(showError: true);
        if (identity is null || !CanRunTargetUserRoleTest() || string.IsNullOrWhiteSpace(selectedAuthTestRoleName))
            return Task.CompletedTask;

        var request = new TestRoleForUserRequestDto
        {
            UserId = identity.Value.UserId,
            UserName = identity.Value.Username,
            RoleName = selectedAuthTestRoleName.Trim()
        };

        return RunTargetAuthorizationTestAsync(
            "AuthorizationManagement.AuthTests.TargetUser.TestRole",
            "api/Test/TestRoleForUser",
            cancellationToken => AuthorizationClient.TestRoleForUserAsync(request, cancellationToken));
    }

    private Task RunTargetUserPermissionNameTestAsync()
    {
        var identity = TryBuildAuthTestIdentity(showError: true);
        if (identity is null || !CanRunTargetUserPermissionNameTest() || string.IsNullOrWhiteSpace(selectedAuthTestPermissionName))
            return Task.CompletedTask;

        var request = new TestPermissionNameForUserRequestDto
        {
            UserId = identity.Value.UserId,
            UserName = identity.Value.Username,
            Permission = selectedAuthTestPermissionName.Trim()
        };

        return RunTargetAuthorizationTestAsync(
            "AuthorizationManagement.AuthTests.TargetUser.TestPermissionName",
            "api/Test/TestPermissionNameForUser",
            cancellationToken => AuthorizationClient.TestPermissionNameForUserAsync(request, cancellationToken));
    }

    private Task RunTargetUserPermissionResourceScopeTestAsync()
    {
        var identity = TryBuildAuthTestIdentity(showError: true);
        if (identity is null || !CanRunTargetUserResourceScopeTest()
            || string.IsNullOrWhiteSpace(authTestResource) || string.IsNullOrWhiteSpace(authTestScope))
            return Task.CompletedTask;

        var request = new TestPermissionForUserRequestDto
        {
            UserId = identity.Value.UserId,
            UserName = identity.Value.Username,
            Resource = authTestResource.Trim(),
            Scope = authTestScope.Trim()
        };

        return RunTargetAuthorizationTestAsync(
            "AuthorizationManagement.AuthTests.TargetUser.TestResourceScope",
            "api/Test/TestPermissionForUser",
            cancellationToken => AuthorizationClient.TestPermissionForUserAsync(request, cancellationToken));
    }

    private async Task RunAuthorizationTestAsync(
        string testNameKey,
        string endpoint,
        Func<CancellationToken, Task<AuthorizationTestResponseDto?>> call)
    {
        isAuthTestBusy = true;
        authTestError = null;

        try
        {
            var result = await ExecuteAsync<AuthorizationTestResponseDto?>(
                endpoint,
                () => call(CancellationToken.None));

            var resultMessage = result?.Message;

            var succeeded = result?.Success ?? true;

            authTestRows =
            [
                new AuthorizationTestRow
                {
                    ExecutedAt = DateTimeOffset.Now,
                    TestName = LanguageService.T(testNameKey),
                    Endpoint = endpoint,
                    Succeeded = succeeded,
                    Message = string.IsNullOrWhiteSpace(resultMessage)
                        ? LanguageService.T("AuthorizationManagement.AuthTests.Success")
                        : resultMessage
                },
                .. authTestRows
            ];

            Snackbar.Add(
                succeeded
                    ? LanguageService.T("AuthorizationManagement.AuthTests.SuccessSnackbar")
                    : (string.IsNullOrWhiteSpace(resultMessage)
                        ? LanguageService.T("AuthorizationManagement.Errors.Generic")
                        : resultMessage),
                succeeded ? Severity.Success : Severity.Warning);
        }
        catch (AuthorizationRequestException ex)
        {
            var message = BuildApiErrorMessage(ex.Error);
            authTestError = message;
            authTestRows =
            [
                new AuthorizationTestRow
                {
                    ExecutedAt = DateTimeOffset.Now,
                    TestName = LanguageService.T(testNameKey),
                    Endpoint = endpoint,
                    Succeeded = false,
                    Message = message
                },
                .. authTestRows
            ];

            Snackbar.Add(message, Severity.Error);
        }
        catch
        {
            var message = LanguageService.T("AuthorizationManagement.Errors.Generic");
            authTestError = message;
            authTestRows =
            [
                new AuthorizationTestRow
                {
                    ExecutedAt = DateTimeOffset.Now,
                    TestName = LanguageService.T(testNameKey),
                    Endpoint = endpoint,
                    Succeeded = false,
                    Message = message
                },
                .. authTestRows
            ];

            Snackbar.Add(message, Severity.Error);
        }
        finally
        {
            isAuthTestBusy = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task RunTargetAuthorizationTestAsync(
        string testNameKey,
        string endpoint,
        Func<CancellationToken, Task<TestAuthorizationForUserResultDto?>> call)
    {
        isAuthTestBusy = true;
        authTestError = null;

        try
        {
            var result = await ExecuteAsync<TestAuthorizationForUserResultDto?>(
                endpoint,
                () => call(CancellationToken.None));

            var resultMessage = BuildTargetUserResultMessage(result);

            authTestRows =
            [
                new AuthorizationTestRow
                {
                    ExecutedAt = DateTimeOffset.Now,
                    TestName = LanguageService.T(testNameKey),
                    Endpoint = endpoint,
                    Succeeded = result?.Success == true,
                    Message = resultMessage
                },
                .. authTestRows
            ];

            Snackbar.Add(
                result?.Success == true
                    ? LanguageService.T("AuthorizationManagement.AuthTests.SuccessSnackbar")
                    : resultMessage,
                result?.Success == true ? Severity.Success : Severity.Warning);
        }
        catch (AuthorizationRequestException ex)
        {
            var message = BuildApiErrorMessage(ex.Error);
            authTestError = message;
            authTestRows =
            [
                new AuthorizationTestRow
                {
                    ExecutedAt = DateTimeOffset.Now,
                    TestName = LanguageService.T(testNameKey),
                    Endpoint = endpoint,
                    Succeeded = false,
                    Message = message
                },
                .. authTestRows
            ];

            Snackbar.Add(message, Severity.Error);
        }
        catch
        {
            var message = LanguageService.T("AuthorizationManagement.Errors.Generic");
            authTestError = message;
            authTestRows =
            [
                new AuthorizationTestRow
                {
                    ExecutedAt = DateTimeOffset.Now,
                    TestName = LanguageService.T(testNameKey),
                    Endpoint = endpoint,
                    Succeeded = false,
                    Message = message
                },
                .. authTestRows
            ];

            Snackbar.Add(message, Severity.Error);
        }
        finally
        {
            isAuthTestBusy = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private string BuildTargetUserResultMessage(TestAuthorizationForUserResultDto? result)
    {
        if (result is null)
            return LanguageService.T("AuthorizationManagement.Errors.Generic");

        var details = result.Details;
        var baseMessage = string.IsNullOrWhiteSpace(result.Message)
            ? LanguageService.T("AuthorizationManagement.AuthTests.Success")
            : result.Message;

        if (details is null)
            return baseMessage;

        var tokens = new List<string>();

        var targetUser = !string.IsNullOrWhiteSpace(details.TargetUserName)
            ? details.TargetUserName
            : details.TargetUserId;
        if (!string.IsNullOrWhiteSpace(targetUser))
            tokens.Add(targetUser);

        if (!string.IsNullOrWhiteSpace(details.CheckedRole))
            tokens.Add(details.CheckedRole);

        if (!string.IsNullOrWhiteSpace(details.CheckedResource))
        {
            var permissionToken = string.IsNullOrWhiteSpace(details.CheckedScope)
                ? details.CheckedResource
                : $"{details.CheckedResource}:{details.CheckedScope}";
            tokens.Add(permissionToken);
        }

        if (tokens.Count == 0)
            return baseMessage;

        return $"{baseMessage} ({string.Join(" | ", tokens)})";
    }

    private static string GetAuthTestRowBackgroundColor(AuthorizationTestRow row) => row.Succeeded
        ? "#e8f5e9"
        : "#ffebee";

    private (string? UserId, string? Username)? TryBuildAuthTestIdentity(bool showError)
    {
        if (!authTestIdentityValid)
        {
            if (showError)
            {
                authTestError = string.IsNullOrWhiteSpace(authTestIdentityValidationMessage)
                    ? LanguageService.T("AuthorizationManagement.UserAccess.Validation.UsernameRequired")
                    : LanguageService.T(authTestIdentityValidationMessage);
                Snackbar.Add(authTestError, Severity.Warning);
            }

            return null;
        }

        if (!string.IsNullOrWhiteSpace(authTestUserIdText))
            return (authTestUserIdText.Trim(), null);

        if (!string.IsNullOrWhiteSpace(authTestUsername))
            return (null, authTestUsername.Trim());

        if (!showError)
            return null;

        authTestError = LanguageService.T("AuthorizationManagement.UserAccess.Validation.UsernameRequired");
        Snackbar.Add(authTestError, Severity.Warning);
        return null;
    }

    private async Task<IReadOnlyList<UserIdentityOption>> SearchAuthTestUsersAsync(string query, CancellationToken cancellationToken)
    {
        authTestError = null;

        try
        {
            var response = await ExecuteAsync<KeycloakUserSearchResponseDto>(
                "api/KeycloakUserAccessManagement/users/search",
                () => AuthorizationClient.SearchUsersAsync(query, cancellationToken: cancellationToken));

            var options = response.Items
                .Select(item => new UserIdentityOption
                {
                    Id = item.Id,
                    Username = item.Username,
                    DisplayName = item.DisplayName,
                    Email = item.Email
                })
                .ToArray();

            if (options.Length > 0)
                return options;

            return
            [
                new UserIdentityOption
                {
                    Username = query.Trim()
                }
            ];
        }
        catch (AuthorizationRequestException ex) when (ex.Error.Status is 400 or 404)
        {
            return [];
        }
        catch (AuthorizationRequestException ex)
        {
            authTestError = BuildUserAccessReadErrorMessage(ex.Error);
            await InvokeAsync(StateHasChanged);
            return [];
        }
        catch (OperationCanceledException)
        {
            return [];
        }
        catch
        {
            authTestError = LanguageService.T("AuthorizationManagement.Errors.Generic");
            await InvokeAsync(StateHasChanged);
            return [];
        }
    }

    private void ClearTargetUserAuthTestIdentity()
    {
        authTestUserIdText = null;
        authTestIdentityValid = false;
        authTestIdentityValidationMessage = null;
    }

    private void ClearTargetUserAuthTestInputs()
    {
        authTestUsername = null;
        ClearTargetUserAuthTestIdentity();
        selectedAuthTestRoleName = null;
        selectedAuthTestPermissionName = null;
        authTestResource = null;
        authTestScope = null;
        authTestError = null;
    }

    private void ClearAuthTestResults()
    {
        authTestRows = [];
        authTestError = null;
    }

    private async Task<IReadOnlyList<UserIdentityOption>> SearchUsersAsync(string query, CancellationToken cancellationToken)
    {
        userAccessError = null;

        try
        {
            var response = await ExecuteAsync<KeycloakUserSearchResponseDto>(
                "api/KeycloakUserAccessManagement/users/search",
                () => AuthorizationClient.SearchUsersAsync(query, cancellationToken: cancellationToken));

            return response.Items
                .Select(item => new UserIdentityOption
                {
                    Id = item.Id,
                    Username = item.Username,
                    DisplayName = item.DisplayName,
                    Email = item.Email
                })
                .ToArray();
        }
        catch (AuthorizationRequestException ex) when (ex.Error.Status is 400 or 404)
        {
            return [];
        }
        catch (AuthorizationRequestException ex)
        {
            userAccessError = BuildUserAccessReadErrorMessage(ex.Error);
            await InvokeAsync(StateHasChanged);
            return [];
        }
        catch (OperationCanceledException)
        {
            return [];
        }
        catch
        {
            userAccessError = LanguageService.T("AuthorizationManagement.Errors.Generic");
            await InvokeAsync(StateHasChanged);
            return [];
        }
    }

    private string GetRoleActionButtonLabel()
    {
        if (selectedUserAccessRoles.Count == 0)
            return LanguageService.T("AuthorizationManagement.UserAccess.AssignRole");

        var selectedAssignedCount = selectedUserAccessRoles.Count(role => role.IsAssigned);
        if (selectedAssignedCount == 0)
            return LanguageService.T("AuthorizationManagement.UserAccess.AssignRole");

        if (selectedAssignedCount == selectedUserAccessRoles.Count)
            return LanguageService.T("AuthorizationManagement.UserAccess.UnassignRole");

        return LanguageService.T("AuthorizationManagement.UserAccess.RoleAction.SelectAction");
    }

    private Color GetRoleActionButtonColor()
    {
        if (selectedUserAccessRoles.Count == 0)
            return Color.Primary;

        var selectedAssignedCount = selectedUserAccessRoles.Count(role => role.IsAssigned);
        if (selectedAssignedCount == 0)
            return Color.Primary;

        if (selectedAssignedCount == selectedUserAccessRoles.Count)
            return Color.Warning;

        return Color.Error;
    }

    private async Task ApplySelectedRolesAsync()
    {
        if (!CanManageAuthorization || selectedUserAccessRoles.Count == 0
            || selectedUserAccessRoles.Any(selected => !rolePermissionRoles.Any(role => string.Equals(role.Name, selected.Name, StringComparison.Ordinal))))
            return;

        var identity = TryBuildIdentity();
        if (identity is null)
            return;
        var version = scopeVersion;

        var assignedSelectedRoles = selectedUserAccessRoles
            .Where(role => role.IsAssigned)
            .ToArray();
        var unassignedSelectedRoles = selectedUserAccessRoles
            .Where(role => !role.IsAssigned)
            .ToArray();

        var assignSelected = unassignedSelectedRoles.Length > 0 && assignedSelectedRoles.Length == 0;
        var unassignSelected = assignedSelectedRoles.Length > 0 && unassignedSelectedRoles.Length == 0;

        bool applyAssignAction;
        bool applyUnassignAction;

        if (assignSelected)
        {
            applyAssignAction = true;
            applyUnassignAction = false;
        }
        else if (unassignSelected)
        {
            applyAssignAction = false;
            applyUnassignAction = true;
        }
        else
        {
            var dialogParameters = new DialogParameters
            {
                [nameof(RoleActionSelectionDialog.AssignedCount)] = assignedSelectedRoles.Length,
                [nameof(RoleActionSelectionDialog.UnassignedCount)] = unassignedSelectedRoles.Length,
                [nameof(RoleActionSelectionDialog.AssignedRoleNames)] = assignedSelectedRoles
                    .Select(role => role.Name)
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray(),
                [nameof(RoleActionSelectionDialog.UnassignedRoleNames)] = unassignedSelectedRoles
                    .Select(role => role.Name)
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray()
            };

            var dialog = await Dialogs.ShowAsync<RoleActionSelectionDialog>(
                LanguageService.T("AuthorizationManagement.UserAccess.RoleAction.Title"),
                dialogParameters);
            var result = await dialog.Result;

            if (result is not { Canceled: false, Data: RoleActionSelectionDialog.RoleActionSelectionDecision selection })
                return;

            applyAssignAction = selection.ApplyAssign;
            applyUnassignAction = selection.ApplyUnassign;
        }

        if (version != scopeVersion || !CanManageAuthorization)
            return;

        var rolesToAssign = applyAssignAction ? unassignedSelectedRoles : [];
        var rolesToUnassign = applyUnassignAction ? assignedSelectedRoles : [];

        if (rolesToAssign.Length == 0 && rolesToUnassign.Length == 0)
        {
            Snackbar.Add(LanguageService.T("AuthorizationManagement.UserAccess.RoleAction.NoMatchingItems"), Severity.Info);
            return;
        }

        isUserAccessBusy = true;
        userAccessError = null;

        try
        {
            foreach (var role in rolesToAssign)
            {
                if (version != scopeVersion || !CanManageAuthorization)
                    return;
                await ExecuteAsync(
                    "api/KeycloakUserAccessManagement/users/roles/assign",
                    () => AuthorizationClient.AssignUserRoleAsync(new AssignUserRoleDto
                    {
                        UserId = identity.Value.UserId,
                        Username = identity.Value.Username,
                        RoleName = role.Name
                    }));
            }

            foreach (var role in rolesToUnassign)
            {
                if (version != scopeVersion || !CanManageAuthorization)
                    return;
                await ExecuteAsync(
                    "api/KeycloakUserAccessManagement/users/roles/unassign",
                    () => AuthorizationClient.UnassignUserRoleAsync(new UnassignUserRoleDto
                    {
                        UserId = identity.Value.UserId,
                        Username = identity.Value.Username,
                        RoleName = role.Name
                    }));
            }

            var successMessages = new List<string>();
            if (rolesToAssign.Length > 0)
                successMessages.Add($"{LanguageService.T("AuthorizationManagement.UserAccess.SuccessRoleAssigned")} ({rolesToAssign.Length})");
            if (rolesToUnassign.Length > 0)
                successMessages.Add($"{LanguageService.T("AuthorizationManagement.UserAccess.SuccessRoleUnassigned")} ({rolesToUnassign.Length})");

            ResetUserAccessSelections();
            Snackbar.Add(string.Join(" | ", successMessages), Severity.Success);
            await ReloadRolePermissionDataAsync();
        }
        catch (AuthorizationRequestException ex)
        {
            userAccessError = BuildApiErrorMessage(ex.Error);
            Snackbar.Add(userAccessError, Severity.Error);
        }
        catch
        {
            userAccessError = LanguageService.T("AuthorizationManagement.Errors.Generic");
            Snackbar.Add(userAccessError, Severity.Error);
        }
        finally
        {
            isUserAccessBusy = false;
        }
    }

    private async Task RefreshAssignedAccessForCurrentIdentityAsync()
    {
        if (!isIdentityValid || (string.IsNullOrWhiteSpace(accessUserIdText) && string.IsNullOrWhiteSpace(accessUsername)))
        {
            ClearAssignedAccessState();
            await InvokeAsync(StateHasChanged);
            return;
        }

        await LoadAssignedAccessAsync(cancellationToken: default);
    }

    private async Task LoadAssignedAccessAsync(CancellationToken cancellationToken)
    {
        var identity = TryBuildReadIdentity();
        if (identity is null)
            return;

        assignedAccessCts.Cancel();
        assignedAccessCts.Dispose();
        assignedAccessCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var linkedToken = assignedAccessCts.Token;

        isAssignedAccessBusy = true;
        userAccessError = null;

        try
        {
            Task<IReadOnlyList<KeycloakRoleDto>> rolesTask;
            Task<IReadOnlyList<EffectiveKeycloakPermissionDto>> permissionsTask;

            if (!string.IsNullOrWhiteSpace(identity.Value.UserId))
            {
                var encodedUserId = Uri.EscapeDataString(identity.Value.UserId);
                rolesTask = ExecuteAsync<IReadOnlyList<KeycloakRoleDto>>(
                    $"api/KeycloakUserAccessManagement/users/{encodedUserId}/roles",
                    () => AuthorizationClient.GetUserRolesAsync(identity.Value.UserId, linkedToken));
                permissionsTask = ExecuteAsync<IReadOnlyList<EffectiveKeycloakPermissionDto>>(
                    $"api/KeycloakUserAccessManagement/users/{encodedUserId}/permissions/effective",
                    () => AuthorizationClient.GetUserEffectivePermissionsAsync(identity.Value.UserId, linkedToken));
            }
            else
            {
                var encodedUsername = Uri.EscapeDataString(identity.Value.Username!);
                rolesTask = ExecuteAsync<IReadOnlyList<KeycloakRoleDto>>(
                    $"api/KeycloakUserAccessManagement/users/by-username/{encodedUsername}/roles",
                    () => AuthorizationClient.GetUserRolesByUsernameAsync(identity.Value.Username!, linkedToken));
                permissionsTask = ExecuteAsync<IReadOnlyList<EffectiveKeycloakPermissionDto>>(
                    $"api/KeycloakUserAccessManagement/users/by-username/{encodedUsername}/permissions/effective",
                    () => AuthorizationClient.GetUserEffectivePermissionsByUsernameAsync(identity.Value.Username!, linkedToken));
            }

            await Task.WhenAll(rolesTask, permissionsTask);
            linkedToken.ThrowIfCancellationRequested();

            assignedRoles = rolesTask.Result;
            effectivePermissions = permissionsTask.Result;
            SyncSelectionsWithAssignedAccess();
            BuildUserRoleAssignmentRows(rolePermissionRoles);
            BuildUserPermissionAssignmentRows(effectivePermissions);
        }
        catch (OperationCanceledException)
        {
        }
        catch (AuthorizationRequestException) when (linkedToken.IsCancellationRequested)
        {
        }
        catch (AuthorizationRequestException ex)
        {
            ClearAssignedAccessState();
            userAccessError = BuildUserAccessReadErrorMessage(ex.Error);
            Snackbar.Add(userAccessError, Severity.Error);
        }
        catch (Exception) when (!linkedToken.IsCancellationRequested)
        {
            ClearAssignedAccessState();
            userAccessError = LanguageService.T("AuthorizationManagement.Errors.Generic");
            Snackbar.Add(userAccessError, Severity.Error);
        }
        finally
        {
            if (!linkedToken.IsCancellationRequested)
                isAssignedAccessBusy = false;

            await InvokeAsync(StateHasChanged);
        }
    }

    private (string? UserId, string? Username)? TryBuildReadIdentity()
    {
        if (!isIdentityValid)
            return null;

        if (!string.IsNullOrWhiteSpace(accessUserIdText))
            return (accessUserIdText.Trim(), null);

        if (!string.IsNullOrWhiteSpace(accessUsername))
            return (null, accessUsername.Trim());

        return null;
    }

    private string BuildUserAccessReadErrorMessage(ApiErrorResponse error) => error.Status switch
    {
        400 => BuildApiErrorMessage(error),
        401 or 403 => LanguageService.T("AuthorizationManagement.AuthorizationDenied"),
        404 => LanguageService.T("AuthorizationManagement.UserAccess.Errors.UserNotFound"),
        _ => BuildApiErrorMessage(error)
    };

    private (Guid? UserId, string? Username)? TryBuildIdentity()
    {
        if (!isIdentityValid)
        {
            userAccessError = string.IsNullOrWhiteSpace(identityValidationMessage)
                ? LanguageService.T("AuthorizationManagement.UserAccess.Validation.UsernameRequired")
                : LanguageService.T(identityValidationMessage);
            Snackbar.Add(userAccessError, Severity.Warning);
            return null;
        }

        if (Guid.TryParse(accessUserIdText, out var parsedUserId))
            return (parsedUserId, null);

        if (string.IsNullOrWhiteSpace(accessUsername))
        {
            userAccessError = LanguageService.T("AuthorizationManagement.UserAccess.Validation.UsernameRequired");
            Snackbar.Add(userAccessError, Severity.Warning);
            return null;
        }

        return (null, accessUsername.Trim());
    }

    private string BuildApiErrorMessage(ApiErrorResponse error)
    {
        var details = error.Errors is { Count: > 0 }
            ? error.Errors
                .Select(apiError =>
                    !string.IsNullOrWhiteSpace(apiError.Code)
                        ? LanguageService.T(apiError.Code, apiError.State ?? new { })
                        : null)
                .Where(message => !string.IsNullOrWhiteSpace(message))
                .ToArray()
            : [];

        var detailText = details.Length > 0
            ? string.Join(Environment.NewLine, details)
            : !string.IsNullOrWhiteSpace(error.Error)
                ? LanguageService.T(error.Error)
                : LanguageService.T("AuthorizationManagement.Errors.Generic");

        return $"{LanguageService.T(StatusErrorKey(error.Status))}: {detailText}";
    }

    private static string StatusErrorKey(int statusCode) => statusCode switch
    {
        400 => "AuthorizationManagement.Errors.Status400",
        401 => "AuthorizationManagement.Errors.Status401",
        403 => "AuthorizationManagement.Errors.Status403",
        404 => "AuthorizationManagement.Errors.Status404",
        409 => "AuthorizationManagement.Errors.Status409",
        500 => "AuthorizationManagement.Errors.Status500",
        _ => "AuthorizationManagement.Errors.Generic"
    };

    private async Task ExecuteAsync(string endpoint, Func<Task> action)
    {
        var normalizedEndpoint = NormalizeEndpoint(endpoint);
        TrackRequest(normalizedEndpoint);

        try
        {
            await action();
            if (TryGetTrackedError(normalizedEndpoint, out var error))
                throw new AuthorizationRequestException(error);
        }
        catch when (TryGetTrackedError(normalizedEndpoint, out var error))
        {
            throw new AuthorizationRequestException(error);
        }
        finally
        {
            UntrackRequest(normalizedEndpoint);
        }
    }

    private async Task<T> ExecuteAsync<T>(string endpoint, Func<Task<T>> action)
    {
        var normalizedEndpoint = NormalizeEndpoint(endpoint);
        TrackRequest(normalizedEndpoint);

        try
        {
            var result = await action();
            if (TryGetTrackedError(normalizedEndpoint, out var error))
                throw new AuthorizationRequestException(error);

            return result;
        }
        catch when (TryGetTrackedError(normalizedEndpoint, out var error))
        {
            throw new AuthorizationRequestException(error);
        }
        finally
        {
            UntrackRequest(normalizedEndpoint);
        }
    }

    private void TrackRequest(string endpoint)
    {
        lock (requestSync)
        {
            trackedRequestEndpoints.Add(endpoint);
            trackedRequestErrors.Remove(endpoint);
        }
    }

    private bool TryGetTrackedError(string endpoint, out ApiErrorResponse error)
    {
        lock (requestSync)
            return trackedRequestErrors.TryGetValue(endpoint, out error!);
    }

    private void UntrackRequest(string endpoint)
    {
        lock (requestSync)
        {
            trackedRequestEndpoints.Remove(endpoint);
            trackedRequestErrors.Remove(endpoint);
        }
    }

    private Task CaptureApiErrorAsync(ApiExceptionNotification notification)
    {
        var endpoint = NormalizeEndpoint(notification.Endpoint);
        lock (requestSync)
        {
            if (trackedRequestEndpoints.Contains(endpoint))
                trackedRequestErrors[endpoint] = notification.Error;
        }

        return Task.CompletedTask;
    }

    private static string NormalizeEndpoint(string endpoint) => endpoint.TrimStart('/');

    private void RefreshPage() => _ = InvokeAsync(StateHasChanged);

    private void OnCurrentUserChanged() => _ = InvokeAsync(async () =>
    {
        assignedAccessCts.Cancel();
        ClearAssignedAccessState();
        rolePermissionRoles = [];
        rolePermissionAllPermissions = [];
        rolePermissionRows = [];
        selectedRolePermissionName = null;
        ResetRolePermissionSelections();
        ClearTargetUserAuthTestInputs();
        ClearAuthTestResults();
        inviteIdentityVersion++;
        tenantInvite = null;
        inviteError = null;
        inviteExpirationDays = null;
        scopeVersion++;
        await InvokeAsync(StateHasChanged);
        if (CanManageAuthorization)
            await ReloadRolePermissionDataAsync();
    });

    /// <inheritdoc />
    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;
        LanguageService.OnChange -= RefreshPage;
        CurrentUser.OnChange -= OnCurrentUserChanged;
        ApiErrors.ExceptionCaptured -= CaptureApiErrorAsync;
        scopeVersion++;
        inviteIdentityVersion++;
        assignedAccessCts.Cancel();
        assignedAccessCts.Dispose();
        GC.SuppressFinalize(this);
    }

    private sealed class TenantInviteResponse
    {
        public string Code { get; set; } = string.Empty;
        public DateTimeOffset ExpiresAt { get; set; }
    }

    private sealed class UserPermissionAssignmentRow
    {
        [GridColumn(DisplayName = "AuthorizationManagement.Permissions.Fields.Name")]
        public string Name { get; init; } = string.Empty;

        [GridColumn(DisplayName = "AuthorizationManagement.Permissions.Fields.Roles")]
        public string Roles { get; init; } = string.Empty;

        [GridColumn(DisplayName = "AuthorizationManagement.UserAccess.AssignedPermissions")]
        public bool IsAssigned { get; init; }
    }

    private sealed class RolePermissionAssignmentRow
    {
        [GridColumn(DisplayName = "AuthorizationManagement.Permissions.Fields.Name")]
        public string Name { get; init; } = string.Empty;

        [GridColumn(DisplayName = "AuthorizationManagement.Permissions.Fields.Resource")]
        public string? Resource { get; init; }

        [GridColumn(DisplayName = "AuthorizationManagement.Permissions.Fields.Scope")]
        public string? Scope { get; init; }

        [GridColumn(DisplayName = "AuthorizationManagement.UserAccess.AssignedPermissions")]
        public bool IsAssigned { get; init; }
    }

    private sealed class AuthorizationTestRow
    {
        [GridColumn(DisplayName = "AuthorizationManagement.AuthTests.ExecutedAt")]
        public DateTimeOffset ExecutedAt { get; init; }

        [GridColumn(DisplayName = "AuthorizationManagement.AuthTests.Name")]
        public string TestName { get; init; } = string.Empty;

        [GridColumn(DisplayName = "AuthorizationManagement.AuthTests.Endpoint")]
        public string Endpoint { get; init; } = string.Empty;

        [GridColumn(DisplayName = "AuthorizationManagement.AuthTests.Succeeded")]
        public bool Succeeded { get; init; }

        [GridColumn(DisplayName = "AuthorizationManagement.AuthTests.Message")]
        public string? Message { get; init; }
    }

    private sealed class AuthorizationRequestException(ApiErrorResponse error) : Exception
    {
        /// <summary>
        /// Captured backend API error payload.
        /// </summary>
        public ApiErrorResponse Error { get; } = error;
    }
}
