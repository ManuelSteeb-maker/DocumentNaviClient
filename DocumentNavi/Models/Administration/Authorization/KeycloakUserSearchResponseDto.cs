namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Paged user search response for Keycloak user access lookup.
/// </summary>
public sealed class KeycloakUserSearchResponseDto
{
    /// <summary>
    /// The matching users for the requested page.
    /// </summary>
    public IReadOnlyList<KeycloakUserSearchItemDto> Items { get; set; } = [];

    /// <summary>
    /// Total number of matches across all pages.
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// One-based response page index.
    /// </summary>
    public int Page { get; set; }

    /// <summary>
    /// Applied page size.
    /// </summary>
    public int PageSize { get; set; }
}
