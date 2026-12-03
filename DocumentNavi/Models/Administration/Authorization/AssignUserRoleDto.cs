namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Request to assign a role to a user.
/// </summary>
public sealed class AssignUserRoleDto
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
    /// Role name to assign.
    /// </summary>
    public string RoleName { get; set; } = string.Empty;
}
