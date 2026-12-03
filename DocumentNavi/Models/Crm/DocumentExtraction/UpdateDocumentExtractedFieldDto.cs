namespace DocumentNavi.Models.Crm.DocumentExtraction;

/// <summary>Corrected value of an existing extracted field, mirrors the backend UpdateDocumentExtractedFieldDto.</summary>
public sealed class UpdateDocumentExtractedFieldDto
{
    /// <summary>Identifier of the extracted field to correct.</summary>
    public Guid Id { get; set; }

    /// <summary>Corrected value.</summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>Corrected normalized value.</summary>
    public string? NormalizedValue { get; set; }

    /// <summary>Hierarchical field path preserved without reconstruction.</summary>
    public string? Path { get; set; }

    /// <summary>Parent field identity preserved without reconstruction.</summary>
    public Guid? ParentFieldId { get; set; }

    /// <summary>Parent field path preserved without reconstruction.</summary>
    public string? ParentPath { get; set; }
}
