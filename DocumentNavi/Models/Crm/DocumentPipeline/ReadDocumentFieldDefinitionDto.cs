using Razor.Components.Common;
using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Crm;

/// <summary>Backend-owned field definition in exactly one model or category scope.</summary>
public sealed class ReadDocumentFieldDefinitionDto : IHasId<Guid>
{
    /// <summary>Definition identifier.</summary>
    [GridColumn(Visible = false)]
    public Guid Id { get; set; }
    /// <summary>Owning tenant identifier.</summary>
    [GridColumn(Visible = false)]
    public Guid TenantId { get; set; }
    /// <summary>Prebuilt model scope, mutually exclusive with category scope.</summary>
    [GridColumn(Visible = false)]
    public Guid? PrebuiltDocumentModelId { get; set; }
    /// <summary>Category scope, mutually exclusive with prebuilt model scope.</summary>
    [GridColumn(Visible = false)]
    public Guid? CategoryId { get; set; }
    /// <summary>Matching extracted field key.</summary>
    [GridColumn(DisplayName = "DocumentFieldDefinition.FieldKey")]
    public string FieldKey { get; set; } = "";
    /// <summary>Localization key for the field label.</summary>
    [GridColumn(DisplayName = "DocumentFieldDefinition.LabelKey")]
    public string LabelKey { get; set; } = "";
    /// <summary>Backend group (Parties, Document, Amounts, Payment, Items or Other).</summary>
    [GridColumn(DisplayName = "DocumentFieldDefinition.Group")]
    public DocumentFieldGroup Group { get; set; }
    /// <summary>Display ordering.</summary>
    [GridColumn(DisplayName = "DocumentFieldDefinition.SortOrder")]
    public int SortOrder { get; set; }
    /// <summary>Optional icon.</summary>
    [GridColumn(DisplayName = "DocumentFieldDefinition.Icon")]
    public string? Icon { get; set; }
    /// <summary>Whether this field belongs in the summary.</summary>
    [GridColumn(DisplayName = "DocumentFieldDefinition.IsKeyField")]
    public bool IsKeyField { get; set; }
    /// <summary>Backend value kind.</summary>
    [GridColumn(DisplayName = "DocumentFieldDefinition.ValueKind")]
    public DocumentFieldValueKind ValueKind { get; set; }
    /// <summary>Whether the backend requires the field.</summary>
    [GridColumn(DisplayName = "DocumentFieldDefinition.IsRequired")]
    public bool IsRequired { get; set; }
    /// <summary>Optional comment.</summary>
    [GridColumn(DisplayName = "DocumentFieldDefinition.Comment")]
    public string? Comment { get; set; }
    /// <summary>Directly scoped model identifier for display and filtering.</summary>
    [GridColumn(DisplayName = "DocumentFieldDefinition.ModelId")]
    public string? ModelId { get; set; }
    /// <summary>Category key for display and filtering.</summary>
    [GridColumn(DisplayName = "DocumentFieldDefinition.CategoryKey")]
    public string? CategoryKey { get; set; }
    /// <summary>Category name for display and filtering.</summary>
    [GridColumn(DisplayName = "DocumentFieldDefinition.CategoryName")]
    public string? CategoryName { get; set; }
    /// <summary>Model configured on the category.</summary>
    [GridColumn(Visible = false)]
    public Guid? CategoryPrebuiltDocumentModelId { get; set; }
    /// <summary>Category model identifier.</summary>
    [GridColumn(Visible = false)]
    public string? CategoryModelId { get; set; }
    /// <summary>Whether this definition was deleted.</summary>
    [GridColumn(Visible = false)]
    public bool IsDeleted { get; set; }
}
