namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Request to unassign a role from a user.
/// </summary>
public sealed class UnassignUserRoleDto
{
    /// <summary>
    /// User identifier. Optional when username is used.
    /// </summary>
    public Guid? UserId { get; set; }

    /// <summary>
    /// Username. Optional when user identifier is used.
    /// </summary>
    public string? Username { get; set; }

    /// <summary>
    /// Role name to unassign.
    /// </summary>
    public string RoleName { get; set; } = string.Empty;
}
