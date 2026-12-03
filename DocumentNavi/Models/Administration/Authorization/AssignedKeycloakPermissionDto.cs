namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Assigned permission projection returned for a selected user.
/// </summary>
public sealed class AssignedKeycloakPermissionDto
{
    /// <summary>
    /// Permission name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional permission resource.
    /// </summary>
    public string? Resource { get; set; }

    /// <summary>
    /// Optional permission scope.
    /// </summary>
    public string? Scope { get; set; }
}
