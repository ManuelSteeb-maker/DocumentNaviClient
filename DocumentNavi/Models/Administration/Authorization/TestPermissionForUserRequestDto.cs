namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Request payload for checking a resource/scope permission for a target user.
/// </summary>
public sealed class TestPermissionForUserRequestDto
{
    /// <summary>
    /// Optional Keycloak user identifier.
    /// </summary>
    public string? UserId { get; set; }

    /// <summary>
    /// Optional Keycloak username.
    /// </summary>
    public string? UserName { get; set; }

    /// <summary>
    /// Permission resource to check.
    /// </summary>
    public string Resource { get; set; } = string.Empty;

    /// <summary>
    /// Permission scope to check.
    /// </summary>
    public string Scope { get; set; } = string.Empty;
}
