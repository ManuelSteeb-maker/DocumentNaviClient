using Razor.Components.Common;
using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Grid row model describing a user-access action target.
/// </summary>
public sealed class UserAccessActionRow : IHasId<int>
{
    /// <summary>
    /// Stable client-side row identifier.
    /// </summary>
    [GridColumn(Visible = false)]
    public int Id { get; set; }

    /// <summary>
    /// Access type group.
    /// </summary>
    [GridColumn(DisplayName = "AuthorizationManagement.UserAccess.Fields.Type")]
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Role or permission name.
    /// </summary>
    [GridColumn(DisplayName = "AuthorizationManagement.UserAccess.Fields.Name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional details shown in the grid.
    /// </summary>
    [GridColumn(DisplayName = "AuthorizationManagement.UserAccess.Fields.Details")]
    public string? Details { get; set; }
}
