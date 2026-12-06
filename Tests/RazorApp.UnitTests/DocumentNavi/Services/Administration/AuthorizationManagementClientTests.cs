using DocumentNavi.Services.Administration;
using Moq;
using Razor.Cqrs;
using Razor.Grid;
using DocumentNavi.Models.Administration.Authorization;

namespace RazorApp.UnitTests.DocumentNavi.Services.Administration;

/// <summary>
/// Unit tests for <see cref="AuthorizationManagementClient"/>.
/// </summary>
public sealed class AuthorizationManagementClientTests
{
    /// <summary>Catalog reads use the service endpoint and fetch all reported pages.</summary>
    [Fact]
    public async Task GetRolesAsync_ReadsAllCatalogPages()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider.Setup(p => p.SendAsync<GridResponse<KeycloakRoleDto>>(
                "api/KeycloakAuthorizationManagement/roles", HttpMethod.Get, null,
                It.Is<IReadOnlyDictionary<string, string?>>(q => q["page"] == "1" && q["pageSize"] == "100"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GridResponse<KeycloakRoleDto> { Items = [new KeycloakRoleDto { Name = "admin" }], TotalPages = 2 });
        provider.Setup(p => p.SendAsync<GridResponse<KeycloakRoleDto>>(
                "api/KeycloakAuthorizationManagement/roles", HttpMethod.Get, null,
                It.Is<IReadOnlyDictionary<string, string?>>(q => q["page"] == "2" && q["pageSize"] == "100"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GridResponse<KeycloakRoleDto> { Items = [new KeycloakRoleDto { Name = "other" }], TotalPages = 2 });

        var roles = await new AuthorizationManagementClient(provider.Object).GetRolesAsync();

        Assert.Equal(new[] { "admin", "other" }, roles.Select(role => role.Name));
        provider.VerifyAll();
    }

    /// <summary>Missing catalog responses fail instead of appearing as an empty catalog.</summary>
    [Fact]
    public async Task GetPermissionsAsync_WhenResponseIsMissing_Throws()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider.Setup(p => p.SendAsync<GridResponse<KeycloakPermissionDto>>(
                "api/KeycloakAuthorizationManagement/permissions", HttpMethod.Get, null,
                It.IsAny<IReadOnlyDictionary<string, string?>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GridResponse<KeycloakPermissionDto>?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => new AuthorizationManagementClient(provider.Object).GetPermissionsAsync());
        provider.VerifyAll();
    }

    /// <summary>
    /// Verifies role permissions use the required user identifier and escaped role name.
    /// </summary>
    [Fact]
    public async Task GetRolePermissionsAsync_IncludesUserIdAndCancellation()
    {
        var expected = new List<KeycloakPermissionDto> { new() { Name = "read" } };
        using var cancellation = new CancellationTokenSource();
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider.Setup(p => p.SendAsync<List<KeycloakPermissionDto>>(
                "api/KeycloakAuthorizationManagement/roles/team%2Flead/permissions",
                HttpMethod.Get,
                null,
                It.Is<IReadOnlyDictionary<string, string?>>(q => q.Count == 1 && q["userId"] == "user-1"),
                cancellation.Token))
            .ReturnsAsync(expected);

        var sut = new AuthorizationManagementClient(provider.Object);
        var result = await sut.GetRolePermissionsAsync(" team/lead ", " user-1 ", cancellation.Token);

        Assert.Same(expected, result);
        provider.VerifyAll();
    }

    /// <summary>
    /// Verifies role permission reads reject a missing user identifier.
    /// </summary>
    [Fact]
    public async Task GetRolePermissionsAsync_WithoutUserId_Throws()
    {
        var sut = new AuthorizationManagementClient(new Mock<ICqrsDataProvider>(MockBehavior.Strict).Object);
        await Assert.ThrowsAsync<ArgumentException>(() => sut.GetRolePermissionsAsync("admin", " "));
    }

    /// <summary>
    /// Verifies search rejects too-short query values.
    /// </summary>
    [Fact]
    public async Task SearchUsersAsync_WithShortQuery_ThrowsArgumentOutOfRangeException()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        var sut = new AuthorizationManagementClient(provider.Object);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => sut.SearchUsersAsync("a"));
    }

    /// <summary>
    /// Verifies search rejects invalid page values.
    /// </summary>
    [Fact]
    public async Task SearchUsersAsync_WithInvalidPage_ThrowsArgumentOutOfRangeException()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        var sut = new AuthorizationManagementClient(provider.Object);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => sut.SearchUsersAsync("john", page: 0));
    }

    /// <summary>
    /// Verifies search rejects invalid page size values.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task SearchUsersAsync_WithInvalidPageSize_ThrowsArgumentOutOfRangeException(int pageSize)
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        var sut = new AuthorizationManagementClient(provider.Object);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => sut.SearchUsersAsync("john", page: 1, pageSize: pageSize));
    }

    /// <summary>
    /// Verifies search calls the expected endpoint with normalized parameters and forwards cancellation.
    /// </summary>
    [Fact]
    public async Task SearchUsersAsync_WithValidInput_CallsExpectedEndpointAndReturnsResponse()
    {
        var expected = new KeycloakUserSearchResponseDto
        {
            Items =
            [
                new KeycloakUserSearchItemDto
                {
                    Id = "u-1",
                    Username = "john"
                }
            ],
            TotalCount = 1,
            Page = 2,
            PageSize = 10
        };

        var cancellation = new CancellationTokenSource().Token;
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider
            .Setup(p => p.SendAsync<KeycloakUserSearchResponseDto>(
                "api/KeycloakUserAccessManagement/users/search",
                HttpMethod.Get,
                null,
                It.Is<IReadOnlyDictionary<string, string?>>(q =>
                    q["query"] == "john" &&
                    q["page"] == "2" &&
                    q["pageSize"] == "10"),
                cancellation))
            .ReturnsAsync(expected);

        var sut = new AuthorizationManagementClient(provider.Object);

        var result = await sut.SearchUsersAsync(" john ", page: 2, pageSize: 10, cancellationToken: cancellation);

        Assert.Same(expected, result);
        provider.VerifyAll();
    }

    /// <summary>
    /// Verifies search maps null response to an empty payload.
    /// </summary>
    [Fact]
    public async Task SearchUsersAsync_WhenResponseIsNull_ReturnsEmptyPayload()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider
            .Setup(p => p.SendAsync<KeycloakUserSearchResponseDto>(
                "api/KeycloakUserAccessManagement/users/search",
                HttpMethod.Get,
                null,
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((KeycloakUserSearchResponseDto?)null);

        var sut = new AuthorizationManagementClient(provider.Object);

        var result = await sut.SearchUsersAsync("john", page: 1, pageSize: 20);

        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalCount);
        Assert.Equal(1, result.Page);
        Assert.Equal(20, result.PageSize);
    }

    /// <summary>
    /// Verifies roles by user id are requested from the user-id endpoint.
    /// </summary>
    [Fact]
    public async Task GetUserRolesAsync_WithUserId_CallsExpectedEndpoint()
    {
        var expected = new List<KeycloakRoleDto> { new() { Name = "admin" } };

        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider
            .Setup(p => p.SendAsync<List<KeycloakRoleDto>>(
                "api/KeycloakUserAccessManagement/users/user-1/roles",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var sut = new AuthorizationManagementClient(provider.Object);

        var result = await sut.GetUserRolesAsync("user-1");

        Assert.Single(result);
        Assert.Equal("admin", result[0].Name);
        provider.VerifyAll();
    }

    /// <summary>
    /// Verifies username-based permissions endpoint and escaping are used.
    /// </summary>
    [Fact]
    public async Task GetUserPermissionsByUsernameAsync_EncodesUsernameAndReturnsPermissions()
    {
        var expected = new List<AssignedKeycloakPermissionDto> { new() { Name = "customerWrite" } };

        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider
            .Setup(p => p.SendAsync<List<AssignedKeycloakPermissionDto>>(
                "api/KeycloakUserAccessManagement/users/by-username/john%40corp.local/permissions",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var sut = new AuthorizationManagementClient(provider.Object);

        var result = await sut.GetUserPermissionsByUsernameAsync("john@corp.local");

        Assert.Single(result);
        Assert.Equal("customerWrite", result[0].Name);
        provider.VerifyAll();
    }

    /// <summary>
    /// Verifies username-based permission reads fail explicitly for a null response.
    /// </summary>
    [Fact]
    public async Task GetUserPermissionsByUsernameAsync_WhenResponseIsNull_Throws()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider
            .Setup(p => p.SendAsync<List<AssignedKeycloakPermissionDto>>(
                "api/KeycloakUserAccessManagement/users/by-username/Test1/permissions",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<AssignedKeycloakPermissionDto>?)null);

        var sut = new AuthorizationManagementClient(provider.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.GetUserPermissionsByUsernameAsync("Test1"));
    }

    /// <summary>
    /// Verifies role assignment to permission uses the expected encoded endpoint.
    /// </summary>
    [Fact]
    public async Task AssignRoleToPermissionAsync_UsesExpectedEndpoint()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider
            .Setup(p => p.SendAsync<object>(
                "api/KeycloakAuthorizationManagement/permissions/Contact%20Read/roles/admin%2Fmanager",
                HttpMethod.Post,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new object());

        var sut = new AuthorizationManagementClient(provider.Object);

        await sut.AssignRoleToPermissionAsync("Contact Read", "admin/manager");

        provider.VerifyAll();
    }

    /// <summary>
    /// Verifies role unassignment from permission uses the expected encoded endpoint.
    /// </summary>
    [Fact]
    public async Task UnassignRoleFromPermissionAsync_UsesExpectedEndpoint()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider
            .Setup(p => p.SendAsync<object>(
                "api/KeycloakAuthorizationManagement/permissions/Contact%20Read/roles/admin%2Fmanager",
                HttpMethod.Delete,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new object());

        var sut = new AuthorizationManagementClient(provider.Object);

        await sut.UnassignRoleFromPermissionAsync("Contact Read", "admin/manager");

        provider.VerifyAll();
    }

    /// <summary>
    /// Verifies policy-attribute test endpoint is called.
    /// </summary>
    [Fact]
    public async Task TestPermissionAttributeAsync_CallsExpectedEndpoint()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider
            .Setup(p => p.SendAsync<AuthorizationTestResponseDto?>(
                "api/Test/TestPermissionAttribute",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthorizationTestResponseDto { Success = true, Message = "Permission granted" });

        var sut = new AuthorizationManagementClient(provider.Object);

        var result = await sut.TestPermissionAttributeAsync();

        Assert.Equal("Permission granted", result?.Message);
        provider.VerifyAll();
    }

    /// <summary>
    /// Verifies user-permission test endpoint is called.
    /// </summary>
    [Fact]
    public async Task TestPermissionUserAsync_CallsExpectedEndpoint()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider
            .Setup(p => p.SendAsync<AuthorizationTestResponseDto?>(
                "api/Test/TestPermissionUserWithResuceAndScope",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthorizationTestResponseDto { Success = true, Message = "Permission granted" });

        var sut = new AuthorizationManagementClient(provider.Object);

        var result = await sut.TestPermissionUserAsync();

        Assert.Equal("Permission granted", result?.Message);
        provider.VerifyAll();
    }

    /// <summary>
    /// Verifies user-permission-name test endpoint is called.
    /// </summary>
    [Fact]
    public async Task TestPermissionUserWithPermissionAsync_CallsExpectedEndpoint()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider
            .Setup(p => p.SendAsync<AuthorizationTestResponseDto?>(
                "api/Test/TestPermissionUserWithPermission",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthorizationTestResponseDto { Success = true, Message = "Permission granted" });

        var sut = new AuthorizationManagementClient(provider.Object);

        var result = await sut.TestPermissionUserWithPermissionAsync();

        Assert.Equal("Permission granted", result?.Message);
        provider.VerifyAll();
    }

    /// <summary>
    /// Verifies role-attribute test endpoint is called.
    /// </summary>
    [Fact]
    public async Task TestPermissionRoleAttributeAsync_CallsExpectedEndpoint()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider
            .Setup(p => p.SendAsync<AuthorizationTestResponseDto?>(
                "api/Test/TestPermissionRoleAttribute",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthorizationTestResponseDto { Success = true, Message = "Permission granted" });

        var sut = new AuthorizationManagementClient(provider.Object);

        var result = await sut.TestPermissionRoleAttributeAsync();

        Assert.Equal("Permission granted", result?.Message);
        provider.VerifyAll();
    }

    /// <summary>
    /// Verifies role test endpoint is called.
    /// </summary>
    [Fact]
    public async Task TestPermissionRoleAsync_CallsExpectedEndpoint()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider
            .Setup(p => p.SendAsync<AuthorizationTestResponseDto?>(
                "api/Test/TestPermissionRole",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthorizationTestResponseDto { Success = true, Message = "Permission granted" });

        var sut = new AuthorizationManagementClient(provider.Object);

        var result = await sut.TestPermissionRoleAsync();

        Assert.Equal("Permission granted", result?.Message);
        provider.VerifyAll();
    }

    /// <summary>
    /// Verifies target-user permission resource/scope endpoint is called.
    /// </summary>
    [Fact]
    public async Task TestPermissionForUserAsync_CallsExpectedEndpoint()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        var payload = new TestPermissionForUserRequestDto
        {
            UserId = "user-id",
            Resource = "resource",
            Scope = "scope"
        };

        provider
            .Setup(p => p.SendAsync<TestAuthorizationForUserResultDto?>(
                "api/Test/TestPermissionForUser",
                HttpMethod.Post,
                payload,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TestAuthorizationForUserResultDto { Success = true, Message = "ok" });

        var sut = new AuthorizationManagementClient(provider.Object);

        var result = await sut.TestPermissionForUserAsync(payload);

        Assert.True(result?.Success);
        provider.VerifyAll();
    }

    /// <summary>
    /// Verifies target-user permission-name endpoint is called.
    /// </summary>
    [Fact]
    public async Task TestPermissionNameForUserAsync_CallsExpectedEndpoint()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        var payload = new TestPermissionNameForUserRequestDto
        {
            UserName = "admin",
            Permission = "Test.Permission"
        };

        provider
            .Setup(p => p.SendAsync<TestAuthorizationForUserResultDto?>(
                "api/Test/TestPermissionNameForUser",
                HttpMethod.Post,
                payload,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TestAuthorizationForUserResultDto { Success = true, Message = "ok" });

        var sut = new AuthorizationManagementClient(provider.Object);

        var result = await sut.TestPermissionNameForUserAsync(payload);

        Assert.True(result?.Success);
        provider.VerifyAll();
    }

    /// <summary>
    /// Verifies target-user role endpoint is called.
    /// </summary>
    [Fact]
    public async Task TestRoleForUserAsync_CallsExpectedEndpoint()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        var payload = new TestRoleForUserRequestDto
        {
            UserName = "admin",
            RoleName = "Admin"
        };

        provider
            .Setup(p => p.SendAsync<TestAuthorizationForUserResultDto?>(
                "api/Test/TestRoleForUser",
                HttpMethod.Post,
                payload,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TestAuthorizationForUserResultDto { Success = true, Message = "ok" });

        var sut = new AuthorizationManagementClient(provider.Object);

        var result = await sut.TestRoleForUserAsync(payload);

        Assert.True(result?.Success);
        provider.VerifyAll();
    }
}
