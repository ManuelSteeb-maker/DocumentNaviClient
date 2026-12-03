using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Masterdata.Localization;

/// <summary>
/// Represents a missing translation entry with its associated properties, including key, culture, tenant ID, and comment.
/// </summary>
public class ReadMissingTranslation
{
    /// <summary>
    /// Gets or sets the unique identifier for the entity.
    /// </summary>
    [GridColumn(Visible = false)]
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the localization key associated with the missing translation entry.
    /// </summary>
    [GridColumn(Width = 500, DisplayName = "Crm.Localization.ReadMissingTranslation.Key")]
    public string Key { get; set; } = default!;

    /// <summary>
    /// Gets or sets the tenant identifier associated with the record.
    /// </summary>
    [GridColumn(Width = 200, DisplayName = "Crm.Localization.ReadMissingTranslation.TenantId")]
    public string? TenantId { get; set; }

    /// <summary>
    /// Culture identifier associated with the missing translation entry.
    /// </summary>
    [GridColumn(Width = 200, DisplayName = "Crm.Localization.ReadMissingTranslation.Culture")]
    public string Culture { get; set; } = default!;

    /// <summary>
    /// Gets or sets the comment associated with the missing translation entry.
    /// </summary>
    [GridColumn(DisplayName = "Crm.Localization.ReadMissingTranslation.Comment")]
    public string? Comment { get; set; }

    /// <summary>
    /// Gets or sets the state of the missing translation entry.
    /// </summary>
    [GridColumn(Width = 100, DisplayName = "Crm.Localization.ReadMissingTranslation.State", Translate = true)]
    public EntityState State { get; set; }
}
