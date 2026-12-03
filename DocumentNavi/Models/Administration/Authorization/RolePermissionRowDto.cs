using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Grid row model used to display permissions linked to a selected role.
/// </summary>
public sealed class RolePermissionRowDto
{
    /// <summary>
    /// Permission name.
    /// </summary>
    [GridColumn(DisplayName = "AuthorizationManagement.Permissions.Fields.Name")]
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Comma-separated role names linked to the permission.
    /// </summary>
    [GridColumn(DisplayName = "AuthorizationManagement.Permissions.Fields.Roles")]
    public string Roles { get; init; } = string.Empty;

    /// <summary>
    /// Resource identifier.
    /// </summary>
    [GridColumn(DisplayName = "AuthorizationManagement.Permissions.Fields.Resource")]
    public string? Resource { get; init; }

    /// <summary>
    /// Scope identifier.
    /// </summary>
    [GridColumn(DisplayName = "AuthorizationManagement.Permissions.Fields.Scope")]
    public string? Scope { get; init; }
}
