using Razor.Components.Common;
using Razor.Components.GenericEdit;
using Razor.Components.GenericGrid;
using System.ComponentModel.DataAnnotations;

namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Read model for Keycloak permission listing.
/// </summary>
public sealed class KeycloakPermissionDto : IHasId<string>, IEquatable<KeycloakPermissionDto>
{
    /// <summary>
    /// Row identifier used by CRUD controls.
    /// </summary>
    [GridColumn(Visible = false)]
    public string Id
    {
        get => Name;
        set => Name = value;
    }

    /// <summary>
    /// Permission name.
    /// </summary>
    [Required]
    [GridColumn(DisplayName = "AuthorizationManagement.Permissions.Fields.Name")]
    [GridEdit(DisplayName = "AuthorizationManagement.Permissions.Fields.Name", Required = true)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Resource identifier.
    /// </summary>
    [Required]
    [GridColumn(DisplayName = "AuthorizationManagement.Permissions.Fields.Resource")]
    [GridEdit(DisplayName = "AuthorizationManagement.Permissions.Fields.Resource", Required = true)]
    public string? Resource { get; set; }

    /// <summary>
    /// Scope identifier.
    /// </summary>
    [Required]
    [GridColumn(DisplayName = "AuthorizationManagement.Permissions.Fields.Scope")]
    [GridEdit(DisplayName = "AuthorizationManagement.Permissions.Fields.Scope", Required = true)]
    public string? Scope { get; set; }

    /// <summary>
    /// Roles linked to the permission.
    /// </summary>
    [GridColumn(Visible = false)]
    [GridEdit(DisplayName = "AuthorizationManagement.Permissions.Fields.Roles")]
    public IReadOnlyList<string> Roles { get; set; } = [];

    /// <summary>
    /// Comma-separated role names linked to the permission.
    /// </summary>
    [GridColumn(DisplayName = "AuthorizationManagement.Permissions.Fields.Roles")]
    public string RolesDisplay => Roles is { Count: > 0 }
        ? string.Join(", ", Roles)
        : string.Empty;

    /// <inheritdoc />
    public bool Equals(KeycloakPermissionDto? other) =>
        other is not null && string.Equals(Id, other.Id, StringComparison.Ordinal);

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is KeycloakPermissionDto other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Id);
}
