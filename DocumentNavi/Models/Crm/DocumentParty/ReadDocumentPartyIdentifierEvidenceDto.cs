using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm;

/// <summary>Evidence item used to justify one party match candidate.</summary>
public sealed class ReadDocumentPartyIdentifierEvidenceDto
{
    /// <summary>Field identity supplying this evidence.</summary>
    public Guid FieldId { get; set; }

    /// <summary>Extraction field path proving this identifier.</summary>
    public string FieldPath { get; set; } = string.Empty;

    /// <summary>Normalized identifier kind.</summary>
    public DocumentPartyIdentifierKind IdentifierKind { get; set; }

    /// <summary>Raw identifier value observed in extraction.</summary>
    public string RawValue { get; set; } = string.Empty;

    /// <summary>Normalized identifier value used by matching.</summary>
    public string NormalizedValue { get; set; } = string.Empty;

    /// <summary>Optional validity start date on the evidence item.</summary>
    public DateOnly? ValidFrom { get; set; }

    /// <summary>Optional validity end date on the evidence item.</summary>
    public DateOnly? ValidTo { get; set; }

    /// <summary>Additional backend payload retained for forward compatibility.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Data { get; set; } = [];
}
