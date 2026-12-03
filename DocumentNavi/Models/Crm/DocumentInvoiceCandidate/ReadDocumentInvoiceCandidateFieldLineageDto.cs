using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm;

/// <summary>Lineage/provenance entry for candidate values.</summary>
public sealed class ReadDocumentInvoiceCandidateFieldLineageDto
{
    /// <summary>Candidate field path this lineage applies to.</summary>
    public string? FieldPath { get; set; }

    /// <summary>Typed value selected for the field.</summary>
    public string? TypedValue { get; set; }

    /// <summary>Extraction field identifier used as source.</summary>
    public Guid? ExtractionFieldId { get; set; }

    /// <summary>Source path in extraction payload.</summary>
    public string? SourcePath { get; set; }

    /// <summary>Structured/XML provenance path when available.</summary>
    public string? XmlPath { get; set; }

    /// <summary>Evidence kind describing how value was produced.</summary>
    public DocumentFieldEvidenceKind EvidenceKind { get; set; }

    /// <summary>Lineage kind describing origin trace.</summary>
    public DocumentInvoiceCandidateLineageKind LineageKind { get; set; }

    /// <summary>Rule identifier or human decision summary.</summary>
    public string? RuleOrDecision { get; set; }

    /// <summary>Serialized spans payload retained for optional visualization.</summary>
    public string? SpansJson { get; set; }

    /// <summary>Optional source span offset.</summary>
    public int? SpanOffset { get; set; }

    /// <summary>Optional source span length.</summary>
    public int? SpanLength { get; set; }

    /// <summary>Additional backend payload retained for forward compatibility.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Data { get; set; } = [];
}
