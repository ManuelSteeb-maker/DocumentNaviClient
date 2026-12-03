using Razor.Components.Common;
using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Masterdata.Localization;

/// <summary>
/// Represents a localization entry with its associated properties, including key, culture, value, version, tenant ID, and comment.
/// </summary>
/// <param name="Id">The unique identifier of the localization entry.</param>
/// <param name="Key">The key of the localization entry.</param>
/// <param name="Culture">The culture of the localization entry.</param>
/// <param name="Value">The value of the localization entry.</param>
/// <param name="Version">The version of the localization entry.</param>
/// <param name="TenantId">The tenant ID of the localization entry.</param>
/// <param name="Comment">The comment associated with the localization entry.</param>
public record ReadLocalization(
[GridColumn(Visible = false)]
Guid Id,
[GridColumn(Width = 450, DisplayName = "DocumentNavi.Models.Masterdata.Localization.Key")]
string Key,
[GridColumn(Editable = true)]
string Value,
[GridColumn(Width = 150, DisplayName = "DocumentNavi.Models.Masterdata.Localization.Culture")]
string Culture,
[GridColumn(Width = 100)]
int Version,
[GridColumn(Width = 150)]
string? TenantId,
string? Comment) : IHasId<Guid>;
