using Razor.Cqrs;
using Razor.Grid;
using DocumentNavi.Models.Administration.Authorization;

namespace DocumentNavi.Services.Administration;

/// <summary>
/// Contract for authorization administration API operations.
/// </summary>
public interface IAuthorizationManagementClient
{
    /// <summary>
    /// Deletes a policy mapping.
    /// </summary>
    Task DeletePolicyMappingAsync(Guid id);

    /// <summary>
    /// Deletes a policy mapping with full delete endpoint.
    /// </summary>
    Task DeletePolicyMappingFullAsync(Guid id);

    /// <summary>
    /// Gets all available Keycloak roles.
    /// </summary>
    Task<IReadOnlyList<KeycloakRoleDto>> GetRolesAsync();

    /// <summary>
    /// Creates a Keycloak role.
    /// </summary>
    Task CreateRoleAsync(CreateKeycloakRoleDto payload);

    /// <summary>
    /// Deletes a Keycloak role.
    /// </summary>
    Task DeleteRoleAsync(string roleName);

    /// <summary>
    /// Gets permissions linked to a role by role name.
    /// </summary>
    Task<IReadOnlyList<KeycloakPermissionDto>> GetRolePermissionsAsync(string roleName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all available Keycloak permissions.
    /// </summary>
    Task<IReadOnlyList<KeycloakPermissionDto>> GetPermissionsAsync();

    /// <summary>
    /// Creates a Keycloak permission.
    /// </summary>
    Task CreatePermissionAsync(CreateKeycloakPermissionDto payload);

    /// <summary>
    /// Deletes a Keycloak permission.
    /// </summary>
    Task DeletePermissionAsync(string permissionName);

    /// <summary>
    /// Assigns a role to an existing Keycloak permission.
    /// </summary>
    Task AssignRoleToPermissionAsync(string permissionName, string roleName);

    /// <summary>
    /// Unassigns a role from an existing Keycloak permission.
    /// </summary>
    Task UnassignRoleFromPermissionAsync(string permissionName, string roleName);

    /// <summary>
    /// Tests authorization policy attribute evaluation endpoint.
    /// </summary>
    Task<AuthorizationTestResponseDto?> TestPermissionAttributeAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Tests current-user permission evaluation endpoint by resource and scope.
    /// </summary>
    Task<AuthorizationTestResponseDto?> TestPermissionUserAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Tests current-user permission evaluation endpoint by permission name.
    /// </summary>
    Task<AuthorizationTestResponseDto?> TestPermissionUserWithPermissionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Tests role attribute evaluation endpoint.
    /// </summary>
    Task<AuthorizationTestResponseDto?> TestPermissionRoleAttributeAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Tests role evaluation endpoint.
    /// </summary>
    Task<AuthorizationTestResponseDto?> TestPermissionRoleAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Tests whether a target user has a resource/scope permission.
    /// </summary>
    Task<TestAuthorizationForUserResultDto?> TestPermissionForUserAsync(TestPermissionForUserRequestDto payload, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tests whether a target user has a permission name.
    /// </summary>
    Task<TestAuthorizationForUserResultDto?> TestPermissionNameForUserAsync(TestPermissionNameForUserRequestDto payload, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tests whether a target user has a role.
    /// </summary>
    Task<TestAuthorizationForUserResultDto?> TestRoleForUserAsync(TestRoleForUserRequestDto payload, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches users that can receive access assignments.
    /// </summary>
    Task<KeycloakUserSearchResponseDto> SearchUsersAsync(string query, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets roles assigned to a user by identifier.
    /// </summary>
    Task<IReadOnlyList<KeycloakRoleDto>> GetUserRolesAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets direct permissions assigned to a user by identifier.
    /// </summary>
    Task<IReadOnlyList<AssignedKeycloakPermissionDto>> GetUserPermissionsAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets effective permissions for a user by identifier.
    /// </summary>
    Task<IReadOnlyList<EffectiveKeycloakPermissionDto>> GetUserEffectivePermissionsAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets roles assigned to a user by username.
    /// </summary>
    Task<IReadOnlyList<KeycloakRoleDto>> GetUserRolesByUsernameAsync(string username, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets direct permissions assigned to a user by username.
    /// </summary>
    Task<IReadOnlyList<AssignedKeycloakPermissionDto>> GetUserPermissionsByUsernameAsync(string username, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets effective permissions for a user by username.
    /// </summary>
    Task<IReadOnlyList<EffectiveKeycloakPermissionDto>> GetUserEffectivePermissionsByUsernameAsync(string username, CancellationToken cancellationToken = default);

    /// <summary>
    /// Assigns a role to a user.
    /// </summary>
    Task AssignUserRoleAsync(AssignUserRoleDto payload);

    /// <summary>
    /// Unassigns a role from a user.
    /// </summary>
    Task UnassignUserRoleAsync(UnassignUserRoleDto payload);

    /// <summary>
    /// Assigns a direct permission to a user.
    /// </summary>
    Task AssignUserPermissionAsync(AssignUserPermissionDto payload);

    /// <summary>
    /// Unassigns a direct permission from a user.
    /// </summary>
    Task UnassignUserPermissionAsync(UnassignUserPermissionDto payload);
}

/// <summary>
/// CQRS-backed implementation for authorization administration endpoints.
/// </summary>
public sealed class AuthorizationManagementClient(ICqrsDataProvider cqrsDataProvider) : IAuthorizationManagementClient
{
    private const string Test = "api/Test";
    private const int MinSearchQueryLength = 2;
    private const int MaxPageSize = 100;

    /// <inheritdoc />
    public Task DeletePolicyMappingAsync(Guid id) =>
        cqrsDataProvider.SendAsync<object>(
            $"api/AuthorizationPolicyMappings/{id}",
            HttpMethod.Delete);

    /// <inheritdoc />
    public Task DeletePolicyMappingFullAsync(Guid id) =>
        cqrsDataProvider.SendAsync<object>(
            $"api/AuthorizationPolicyMappings/{id}/full",
            HttpMethod.Delete);

    /// <inheritdoc />
    public async Task<IReadOnlyList<KeycloakRoleDto>> GetRolesAsync()
    {
        var page = await cqrsDataProvider.SendAsync<GridResponse<KeycloakRoleDto>>(
            "api/KeycloakAuthorizationManagement/roles?page=1&pageSize=1000",
            HttpMethod.Get);

        return page?.Items ?? [];
    }

    /// <inheritdoc />
    public Task CreateRoleAsync(CreateKeycloakRoleDto payload) =>
        cqrsDataProvider.SendAsync<object>(
            "api/KeycloakAuthorizationManagement/roles",
            HttpMethod.Post,
            body: payload);

    /// <inheritdoc />
    public Task DeleteRoleAsync(string roleName) =>
        cqrsDataProvider.SendAsync<object>(
            $"api/KeycloakAuthorizationManagement/roles/{Uri.EscapeDataString(roleName)}",
            HttpMethod.Delete);

    /// <inheritdoc />
    public async Task<IReadOnlyList<KeycloakPermissionDto>> GetRolePermissionsAsync(string roleName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(roleName))
            throw new ArgumentException("Role name is required.", nameof(roleName));

        var result = await cqrsDataProvider.SendAsync<List<KeycloakPermissionDto>>(
            $"api/KeycloakAuthorizationManagement/roles/{Uri.EscapeDataString(roleName.Trim())}/permissions",
            HttpMethod.Get,
            cancellationToken: cancellationToken);

        return result ?? [];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<KeycloakPermissionDto>> GetPermissionsAsync()
    {
        var page = await cqrsDataProvider.SendAsync<GridResponse<KeycloakPermissionDto>>(
            "api/KeycloakAuthorizationManagement/permissions?page=1&pageSize=1000",
            HttpMethod.Get);

        return page?.Items ?? [];
    }

    /// <inheritdoc />
    public Task CreatePermissionAsync(CreateKeycloakPermissionDto payload) =>
        cqrsDataProvider.SendAsync<object>(
            "api/KeycloakAuthorizationManagement/permissions",
            HttpMethod.Post,
            body: payload);

    /// <inheritdoc />
    public Task DeletePermissionAsync(string permissionName) =>
        cqrsDataProvider.SendAsync<object>(
            $"api/KeycloakAuthorizationManagement/permissions/{Uri.EscapeDataString(permissionName)}",
            HttpMethod.Delete);

    /// <inheritdoc />
    public Task AssignRoleToPermissionAsync(string permissionName, string roleName) =>
        cqrsDataProvider.SendAsync<object>(
            $"api/KeycloakAuthorizationManagement/permissions/{Uri.EscapeDataString(permissionName)}/roles/{Uri.EscapeDataString(roleName)}",
            HttpMethod.Post);

    /// <inheritdoc />
    public Task UnassignRoleFromPermissionAsync(string permissionName, string roleName) =>
        cqrsDataProvider.SendAsync<object>(
            $"api/KeycloakAuthorizationManagement/permissions/{Uri.EscapeDataString(permissionName)}/roles/{Uri.EscapeDataString(roleName)}",
            HttpMethod.Delete);

    /// <inheritdoc />
    public async Task<KeycloakUserSearchResponseDto> SearchUsersAsync(string query, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Trim().Length < MinSearchQueryLength)
            throw new ArgumentOutOfRangeException(nameof(query), $"Query must be at least {MinSearchQueryLength} characters long.");

        if (page < 1)
            throw new ArgumentOutOfRangeException(nameof(page), "Page must be greater than or equal to 1.");

        if (pageSize is < 1 or > MaxPageSize)
            throw new ArgumentOutOfRangeException(nameof(pageSize), $"Page size must be between 1 and {MaxPageSize}.");

        var response = await cqrsDataProvider.SendAsync<KeycloakUserSearchResponseDto>(
            "api/KeycloakUserAccessManagement/users/search",
            HttpMethod.Get,
            queryParameters: new Dictionary<string, string?>
            {
                ["query"] = query.Trim(),
                ["page"] = page.ToString(),
                ["pageSize"] = pageSize.ToString()
            },
            cancellationToken: cancellationToken);

        return response ?? new KeycloakUserSearchResponseDto
        {
            Items = [],
            TotalCount = 0,
            Page = page,
            PageSize = pageSize
        };
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<KeycloakRoleDto>> GetUserRolesAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User identifier is required.", nameof(userId));

        var result = await cqrsDataProvider.SendAsync<List<KeycloakRoleDto>>(
            $"api/KeycloakUserAccessManagement/users/{Uri.EscapeDataString(userId.Trim())}/roles",
            HttpMethod.Get,
            cancellationToken: cancellationToken);

        return result ?? [];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AssignedKeycloakPermissionDto>> GetUserPermissionsAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User identifier is required.", nameof(userId));

        var result = await cqrsDataProvider.SendAsync<List<AssignedKeycloakPermissionDto>>(
            $"api/KeycloakUserAccessManagement/users/{Uri.EscapeDataString(userId.Trim())}/permissions",
            HttpMethod.Get,
            cancellationToken: cancellationToken);

        return result ?? [];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EffectiveKeycloakPermissionDto>> GetUserEffectivePermissionsAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User identifier is required.", nameof(userId));

        var result = await cqrsDataProvider.SendAsync<List<EffectiveKeycloakPermissionDto>>(
            $"api/KeycloakUserAccessManagement/users/{Uri.EscapeDataString(userId.Trim())}/permissions/effective",
            HttpMethod.Get,
            cancellationToken: cancellationToken);

        return result ?? [];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<KeycloakRoleDto>> GetUserRolesByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentException("Username is required.", nameof(username));

        var result = await cqrsDataProvider.SendAsync<List<KeycloakRoleDto>>(
            $"api/KeycloakUserAccessManagement/users/by-username/{Uri.EscapeDataString(username.Trim())}/roles",
            HttpMethod.Get,
            cancellationToken: cancellationToken);

        return result ?? [];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AssignedKeycloakPermissionDto>> GetUserPermissionsByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentException("Username is required.", nameof(username));

        var result = await cqrsDataProvider.SendAsync<List<AssignedKeycloakPermissionDto>>(
            $"api/KeycloakUserAccessManagement/users/by-username/{Uri.EscapeDataString(username.Trim())}/permissions",
            HttpMethod.Get,
            cancellationToken: cancellationToken);

        return result ?? [];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EffectiveKeycloakPermissionDto>> GetUserEffectivePermissionsByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentException("Username is required.", nameof(username));

        var result = await cqrsDataProvider.SendAsync<List<EffectiveKeycloakPermissionDto>>(
            $"api/KeycloakUserAccessManagement/users/by-username/{Uri.EscapeDataString(username.Trim())}/permissions/effective",
            HttpMethod.Get,
            cancellationToken: cancellationToken);

        return result ?? [];
    }

    /// <inheritdoc />
    public Task AssignUserRoleAsync(AssignUserRoleDto payload) =>
        cqrsDataProvider.SendAsync<object>(
            "api/KeycloakUserAccessManagement/users/roles/assign",
            HttpMethod.Post,
            body: payload);

    /// <inheritdoc />
    public Task UnassignUserRoleAsync(UnassignUserRoleDto payload) =>
        cqrsDataProvider.SendAsync<object>(
            "api/KeycloakUserAccessManagement/users/roles/unassign",
            HttpMethod.Post,
            body: payload);

    /// <inheritdoc />
    public Task AssignUserPermissionAsync(AssignUserPermissionDto payload) =>
        cqrsDataProvider.SendAsync<object>(
            "api/KeycloakUserAccessManagement/users/permissions/assign",
            HttpMethod.Post,
            body: payload);

    /// <inheritdoc />
    public Task UnassignUserPermissionAsync(UnassignUserPermissionDto payload) =>
        cqrsDataProvider.SendAsync<object>(
            "api/KeycloakUserAccessManagement/users/permissions/unassign",
            HttpMethod.Post,
            body: payload);

    /// <inheritdoc />
    public Task<AuthorizationTestResponseDto?> TestPermissionAttributeAsync(CancellationToken cancellationToken = default) =>
        cqrsDataProvider.SendAsync<AuthorizationTestResponseDto?>(
            "api/Test/TestPermissionAttribute",
            HttpMethod.Get,
            cancellationToken: cancellationToken);

    /// <inheritdoc />
    public Task<AuthorizationTestResponseDto?> TestPermissionUserAsync(CancellationToken cancellationToken = default) =>
        cqrsDataProvider.SendAsync<AuthorizationTestResponseDto?>(
            "api/Test/TestPermissionUserWithResuceAndScope",
            HttpMethod.Get,
            cancellationToken: cancellationToken);

    /// <inheritdoc />
    public Task<AuthorizationTestResponseDto?> TestPermissionUserWithPermissionAsync(CancellationToken cancellationToken = default) =>
        cqrsDataProvider.SendAsync<AuthorizationTestResponseDto?>(
            "api/Test/TestPermissionUserWithPermission",
            HttpMethod.Get,
            cancellationToken: cancellationToken);

    /// <inheritdoc />
    public Task<AuthorizationTestResponseDto?> TestPermissionRoleAttributeAsync(CancellationToken cancellationToken = default) =>
        cqrsDataProvider.SendAsync<AuthorizationTestResponseDto?>(
            "api/Test/TestPermissionRoleAttribute",
            HttpMethod.Get,
            cancellationToken: cancellationToken);

    /// <inheritdoc />
    public Task<AuthorizationTestResponseDto?> TestPermissionRoleAsync(CancellationToken cancellationToken = default) =>
        cqrsDataProvider.SendAsync<AuthorizationTestResponseDto?>(
            "api/Test/TestPermissionRole",
            HttpMethod.Get,
            cancellationToken: cancellationToken);

    /// <inheritdoc />
    public Task<TestAuthorizationForUserResultDto?> TestPermissionForUserAsync(TestPermissionForUserRequestDto payload, CancellationToken cancellationToken = default) =>
        cqrsDataProvider.SendAsync<TestAuthorizationForUserResultDto?>(
            "api/Test/TestPermissionForUser",
            HttpMethod.Post,
            body: payload,
            cancellationToken: cancellationToken);

    /// <inheritdoc />
    public Task<TestAuthorizationForUserResultDto?> TestPermissionNameForUserAsync(TestPermissionNameForUserRequestDto payload, CancellationToken cancellationToken = default) =>
        cqrsDataProvider.SendAsync<TestAuthorizationForUserResultDto?>(
            "api/Test/TestPermissionNameForUser",
            HttpMethod.Post,
            body: payload,
            cancellationToken: cancellationToken);

    /// <inheritdoc />
    public Task<TestAuthorizationForUserResultDto?> TestRoleForUserAsync(TestRoleForUserRequestDto payload, CancellationToken cancellationToken = default) =>
        cqrsDataProvider.SendAsync<TestAuthorizationForUserResultDto?>(
            "api/Test/TestRoleForUser",
            HttpMethod.Post,
            body: payload,
            cancellationToken: cancellationToken);
}
