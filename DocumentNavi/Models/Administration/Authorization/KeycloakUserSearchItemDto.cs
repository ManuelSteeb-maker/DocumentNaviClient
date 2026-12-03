namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Search result item for resolving a Keycloak user.
/// </summary>
public sealed class KeycloakUserSearchItemDto
{
    /// <summary>
    /// Backend user identifier.
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Unique username.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Optional email address.
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Optional display name.
    /// </summary>
    public string? DisplayName { get; set; }
}
