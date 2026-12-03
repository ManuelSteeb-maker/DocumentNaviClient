namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Request to assign a direct permission to a user.
/// </summary>
public sealed class AssignUserPermissionDto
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
    /// Permission name to assign.
    /// </summary>
    public string PermissionName { get; set; } = string.Empty;
}
