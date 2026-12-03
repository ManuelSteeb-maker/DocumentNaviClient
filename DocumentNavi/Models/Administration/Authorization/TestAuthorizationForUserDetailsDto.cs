namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Detailed authorization information resolved for a target user.
/// </summary>
public sealed class TestAuthorizationForUserDetailsDto
{
    /// <summary>
    /// Resolved user identifier.
    /// </summary>
    public string? TargetUserId { get; set; }

    /// <summary>
    /// Resolved username.
    /// </summary>
    public string? TargetUserName { get; set; }

    /// <summary>
    /// Role evaluated by the endpoint.
    /// </summary>
    public string? CheckedRole { get; set; }

    /// <summary>
    /// Resource evaluated by the endpoint.
    /// </summary>
    public string? CheckedResource { get; set; }

    /// <summary>
    /// Scope evaluated by the endpoint.
    /// </summary>
    public string? CheckedScope { get; set; }

    /// <summary>
    /// Role evaluation result when requested.
    /// </summary>
    public bool? HasRole { get; set; }

    /// <summary>
    /// Permission evaluation result when requested.
    /// </summary>
    public bool? HasPermission { get; set; }

    /// <summary>
    /// Resolved target-user roles.
    /// </summary>
    public IReadOnlyList<string> Roles { get; set; } = [];

    /// <summary>
    /// Resolved target-user permissions.
    /// </summary>
    public IReadOnlyList<string> Permissions { get; set; } = [];
}
