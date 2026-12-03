namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Request payload for checking a permission name for a target user.
/// </summary>
public sealed class TestPermissionNameForUserRequestDto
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
    /// Permission name to check.
    /// </summary>
    public string Permission { get; set; } = string.Empty;
}
