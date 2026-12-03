using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm;

/// <summary>Corrected invoice candidate line payload for review requests.</summary>
public sealed class ReviewDocumentInvoiceCandidateLineDto
{
    /// <summary>Line position/order index.</summary>
    public int Position { get; set; }

    /// <summary>Line description.</summary>
    public string? Description { get; set; }

    /// <summary>Line quantity.</summary>
    public decimal? Quantity { get; set; }

    /// <summary>Unit price.</summary>
    public decimal? UnitPrice { get; set; }

    /// <summary>Line net amount.</summary>
    public decimal? NetAmount { get; set; }

    /// <summary>Line tax amount.</summary>
    public decimal? TaxAmount { get; set; }

    /// <summary>Line gross amount.</summary>
    public decimal? GrossAmount { get; set; }

    /// <summary>Line tax rate percent.</summary>
    public decimal? TaxRatePercent { get; set; }

    /// <summary>Tax semantics for the line.</summary>
    [JsonConverter(typeof(JsonNumberEnumConverter<DocumentInvoiceTaxSemantics>))]
    public DocumentInvoiceTaxSemantics TaxSemantics { get; set; }

    /// <summary>Additional backend payload retained for forward compatibility.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Data { get; set; } = [];
}
