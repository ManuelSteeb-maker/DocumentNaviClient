using Razor.Components.Common;
using Razor.Components.GenericEdit;
using Razor.Components.GenericGrid;
using System.ComponentModel.DataAnnotations;

namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Read model for Keycloak role listing.
/// </summary>
public sealed class KeycloakRoleDto : IHasId<string>, IEquatable<KeycloakRoleDto>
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
    /// Indicates whether the role is currently assigned to the selected user in user-access workflows.
    /// </summary>
    [GridColumn(DisplayName = "AuthorizationManagement.Roles.Fields.IsAssigned", Visible = true)]
    public bool IsAssigned { get; set; }

    /// <summary>
    /// Role name.
    /// </summary>
    [Required]
    [GridColumn(DisplayName = "AuthorizationManagement.Roles.Fields.Name")]
    [GridEdit(DisplayName = "AuthorizationManagement.Roles.Fields.Name", Required = true)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional role description.
    /// </summary>
    [GridColumn(DisplayName = "AuthorizationManagement.Roles.Fields.Description")]
    [GridEdit(DisplayName = "AuthorizationManagement.Roles.Fields.Description")]
    public string? Description { get; set; }

    /// <inheritdoc />
    public bool Equals(KeycloakRoleDto? other) =>
        other is not null && string.Equals(Id, other.Id, StringComparison.Ordinal);

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is KeycloakRoleDto other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Id);
}
