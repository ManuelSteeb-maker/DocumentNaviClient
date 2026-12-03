namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Request payload for checking a role for a target user.
/// </summary>
public sealed class TestRoleForUserRequestDto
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
    /// Role name to check.
    /// </summary>
    public string RoleName { get; set; } = string.Empty;
}
