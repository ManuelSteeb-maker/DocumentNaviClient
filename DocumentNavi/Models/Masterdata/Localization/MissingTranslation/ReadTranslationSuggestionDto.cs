using Razor.Components.Common;
using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Masterdata.Localization;

/// <summary>
/// 
/// </summary>
/// <param name="Id"></param>
/// <param name="Key"></param>
/// <param name="Value"></param>
/// <param name="Culture"></param>
/// <param name="TenantId"></param>
/// <param name="Version"></param>
/// <param name="Comment"></param>
public record ReadTranslationSuggestionDto(
    Guid Id,
    string Key,
    [GridColumn(Editable = true)]
    string Value,
    string Culture,
    string? TenantId,
    int Version,
    string? Comment) : IHasId<Guid>;
