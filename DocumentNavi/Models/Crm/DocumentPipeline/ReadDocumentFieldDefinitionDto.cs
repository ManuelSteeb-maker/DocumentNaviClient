namespace DocumentNavi.Models.Crm;

/// <summary>Backend-owned field definition in exactly one model or category scope.</summary>
public sealed class ReadDocumentFieldDefinitionDto
{
    /// <summary>Prebuilt model scope, mutually exclusive with category scope.</summary>
    public Guid? PrebuiltDocumentModelId { get; set; }
    /// <summary>Category scope, mutually exclusive with prebuilt model scope.</summary>
    public Guid? CategoryId { get; set; }
    /// <summary>Matching extracted field key.</summary>
    public string FieldKey { get; set; } = "";
    /// <summary>Localization key for the field label.</summary>
    public string LabelKey { get; set; } = "";
    /// <summary>Backend group (Parties, Document, Amounts, Payment, Items or Other).</summary>
    public DocumentFieldGroup Group { get; set; }
    /// <summary>Display ordering.</summary>
    public int SortOrder { get; set; }
    /// <summary>Optional icon.</summary>
    public string? Icon { get; set; }
    /// <summary>Whether this field belongs in the summary.</summary>
    public bool IsKeyField { get; set; }
    /// <summary>Backend value kind.</summary>
    public DocumentFieldValueKind ValueKind { get; set; }
    /// <summary>Whether the backend requires the field.</summary>
    public bool IsRequired { get; set; }
}
