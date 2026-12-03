using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Crm.DocumentExtraction;

/// <summary>Read model of a single extracted field, mirrors the backend ReadDocumentExtractedFieldDto.</summary>
public sealed class ReadDocumentExtractedFieldDto
{
    /// <summary>Stable field identifier.</summary>
    [GridColumn(Visible = false)]
    public Guid Id { get; set; }

    /// <summary>Field key, for example Iban or Amount.</summary>
    public string FieldKey { get; set; } = string.Empty;

    /// <summary>Value as extracted from the document.</summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>Normalized value used for filtering and comparison.</summary>
    public string? NormalizedValue { get; set; }

    /// <summary>Provider-specific typed value preserved as string representation.</summary>
    public string? TypedValue { get; set; }

    /// <summary>Confidence of the extracted value, between 0 and 1.</summary>
    public decimal? Confidence { get; set; }

    /// <summary>Provider XML path, when extraction originated from structured input.</summary>
    public string? XmlPath { get; set; }

    /// <summary>Hierarchical field path returned by the extraction service.</summary>
    public string? Path { get; set; }
    /// <summary>Backend field type, represented as a string or numeric enum value.</summary>
    public object? FieldType { get; set; }
    /// <summary>Bounding polygons on one or more analysis pages.</summary>
    public List<DocumentFieldRegion>? Regions { get; set; }
    /// <summary>Zero-based UTF-16 offset into AnalysisContent, never ExtractedText.</summary>
    public int? SpanOffset { get; set; }
    /// <summary>Length of the analysis span in UTF-16 code units.</summary>
    public int? SpanLength { get; set; }

    /// <summary>All analysis spans in UTF-16 offsets for this field.</summary>
    public List<DocumentFieldSpanDto> Spans { get; set; } = [];

    /// <summary>Classification of evidence origin for this field value.</summary>
    public DocumentFieldEvidenceKind EvidenceKind { get; set; }

    /// <summary>Input paths that contributed to this field's evidence.</summary>
    public List<string> EvidenceInputPaths { get; set; } = [];

    /// <summary>Deterministic rule identifier used to infer or calculate the value.</summary>
    public string? EvidenceRule { get; set; }

    /// <summary>Direct hierarchical child fields.</summary>
    public List<ReadDocumentExtractedFieldDto> Children { get; set; } = [];
    /// <summary>Whether this field is part of a line-item hierarchy.</summary>
    public bool IsLineItem { get; set; }
    /// <summary>Zero-based line-item index, when this is a line-item field.</summary>
    public int? LineItemIndex { get; set; }
    /// <summary>Whether this field is a layout table container.</summary>
    public bool IsTable { get; set; }
    /// <summary>Whether this field is a layout table row.</summary>
    public bool IsTableRow { get; set; }
    /// <summary>Whether this field is a layout table cell.</summary>
    public bool IsTableCell { get; set; }
    /// <summary>Layout table index.</summary>
    public int? TableIndex { get; set; }
    /// <summary>Layout table row index.</summary>
    public int? TableRowIndex { get; set; }
    /// <summary>Layout table column index.</summary>
    public int? TableColumnIndex { get; set; }
    /// <summary>Parent field identity for nested values and line items.</summary>
    public Guid? ParentFieldId { get; set; }
    /// <summary>Backend parent path when a parent identity is unavailable.</summary>
    public string? ParentPath { get; set; }
    /// <summary>Stable backend ordering within the parent.</summary>
    public int SortOrder { get; set; }
    /// <summary>Optional definition attached directly to this field.</summary>
    public ReadDocumentFieldDefinitionDto? Definition { get; set; }
    /// <summary>Backend group, falling back to Other for unknown fields.</summary>
    public DocumentFieldGroup? Group { get; set; }
    /// <summary>Optional backend localization key override.</summary>
    public string? LabelKey { get; set; }
    /// <summary>Whether this field belongs in the quick summary.</summary>
    public bool IsKeyField { get; set; }
    /// <summary>Localized validation and cross-entity hints.</summary>
    public List<DocumentReviewHint> Hints { get; set; } = [];
    /// <summary>Whether a reviewer has confirmed this value.</summary>
    public bool IsConfirmed { get; set; }
    /// <summary>Whether the backend marks this value as already edited by a reviewer.</summary>
    public bool IsEdited { get; set; }

    /// <summary>Exact parsed monetary amount; null for malformed or missing values.</summary>
    public decimal? MonetaryAmount { get; set; }

    /// <summary>Explicit parsed currency code; null for missing or invalid currency.</summary>
    public string? MonetaryCurrency { get; set; }
}
