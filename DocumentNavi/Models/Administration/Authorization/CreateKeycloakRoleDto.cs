namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Create request for a Keycloak role.
/// </summary>
public sealed class CreateKeycloakRoleDto
{
    /// <summary>
    /// Role name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional role description.
    /// </summary>
    public string? Description { get; set; }
}
