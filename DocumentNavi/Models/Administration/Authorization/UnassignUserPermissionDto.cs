namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Request to unassign a direct permission from a user.
/// </summary>
public sealed class UnassignUserPermissionDto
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
    /// Permission name to unassign.
    /// </summary>
    public string PermissionName { get; set; } = string.Empty;
}
