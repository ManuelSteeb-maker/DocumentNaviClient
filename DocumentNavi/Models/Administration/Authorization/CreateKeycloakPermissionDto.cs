namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Create request for a Keycloak permission.
/// </summary>
public sealed class CreateKeycloakPermissionDto
{
    /// <summary>
    /// Permission name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Resource identifier.
    /// </summary>
    public string Resource { get; set; } = string.Empty;

    /// <summary>
    /// Scope identifier.
    /// </summary>
    public string Scope { get; set; } = string.Empty;

    /// <summary>
    /// Roles linked to this permission.
    /// </summary>
    public IReadOnlyList<string> Roles { get; set; } = [];
}
