using System.ComponentModel.DataAnnotations;
using Razor.Components.GenericEdit;

namespace DocumentNavi.Models.Crm;

/// <summary>Editable metadata of a category-scoped definition.</summary>
public class DocumentFieldDefinitionEditModel
{
    /// <summary>Category scope of a category-scoped definition.</summary>
    [GridEdit(DisplayName = "DocumentFieldDefinition.Category", Required = true, ReferenceDataEndpoint = "api/DocumentCategory/categoriesFilter?page=1&pageSize=500", ReferenceDataDisplayProperty = "name", ReferenceDataValueProperty = "id")]
    public virtual Guid? CategoryId { get; set; }

    /// <summary>Extraction field path; immutable after creation.</summary>
    [GridEdit(DisplayName = "DocumentFieldDefinition.FieldKey", ReadOnly = true)]
    public virtual string FieldKey { get; set; } = string.Empty;

    /// <summary>Localization key.</summary>
    [Required, StringLength(200)]
    [GridEdit(DisplayName = "DocumentFieldDefinition.LabelKey", Required = true)]
    public string LabelKey { get; set; } = string.Empty;

    /// <summary>Presentation group.</summary>
    [GridEdit(DisplayName = "DocumentFieldDefinition.Group")]
    public DocumentFieldGroup Group { get; set; }

    /// <summary>Presentation order.</summary>
    [Range(0, int.MaxValue)]
    [GridEdit(DisplayName = "DocumentFieldDefinition.SortOrder")]
    public int SortOrder { get; set; }

    /// <summary>Optional presentation icon.</summary>
    [StringLength(100)]
    [GridEdit(DisplayName = "DocumentFieldDefinition.Icon")]
    public string? Icon { get; set; }

    /// <summary>Whether this is a key field.</summary>
    [GridEdit(DisplayName = "DocumentFieldDefinition.IsKeyField")]
    public bool IsKeyField { get; set; }

    /// <summary>Expected value type.</summary>
    [GridEdit(DisplayName = "DocumentFieldDefinition.ValueKind")]
    public DocumentFieldValueKind ValueKind { get; set; }

    /// <summary>Whether a value is required.</summary>
    [GridEdit(DisplayName = "DocumentFieldDefinition.IsRequired")]
    public bool IsRequired { get; set; }

    /// <summary>Optional comment.</summary>
    [GridEdit(DisplayName = "DocumentFieldDefinition.Comment", Size = EditFieldSize.Large)]
    public string? Comment { get; set; }
}

/// <summary>Editing a model-scoped definition cannot change its scope.</summary>
public sealed class ModelScopedDocumentFieldDefinitionEditModel : DocumentFieldDefinitionEditModel
{
    /// <inheritdoc />
    [GridEdit(Visible = false)]
    public override Guid? CategoryId { get; set; }
}

/// <summary>New category-scoped definition including its immutable field path.</summary>
public class CreateDocumentFieldDefinitionEditModel : DocumentFieldDefinitionEditModel
{
    /// <inheritdoc />
    [Required, StringLength(200)]
    [GridEdit(DisplayName = "DocumentFieldDefinition.FieldKey", Required = true)]
    public override string FieldKey { get; set; } = string.Empty;
}

/// <summary>New model-scoped definition.</summary>
public sealed class CreateModelScopedDocumentFieldDefinitionEditModel : CreateDocumentFieldDefinitionEditModel
{
    /// <inheritdoc />
    [GridEdit(Visible = false)]
    public override Guid? CategoryId { get; set; }

    /// <summary>Model scope.</summary>
    [GridEdit(DisplayName = "DocumentFieldDefinition.Model", Required = true, ReferenceDataEndpoint = "api/PrebuiltDocumentModel?page=1&pageSize=500", ReferenceDataDisplayProperty = "modelId", ReferenceDataValueProperty = "id")]
    public Guid? PrebuiltDocumentModelId { get; set; }
}
