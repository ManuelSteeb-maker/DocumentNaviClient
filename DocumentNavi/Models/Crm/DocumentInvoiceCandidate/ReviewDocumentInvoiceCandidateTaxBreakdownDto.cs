using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm;

/// <summary>Corrected invoice candidate tax-breakdown payload for review requests.</summary>
public sealed class ReviewDocumentInvoiceCandidateTaxBreakdownDto
{
    /// <summary>Tax category label when available.</summary>
    public string? Category { get; set; }

    /// <summary>Tax rate in percent when available.</summary>
    public decimal? TaxRatePercent { get; set; }

    /// <summary>Taxable net amount for this bucket.</summary>
    public decimal? NetAmount { get; set; }

    /// <summary>Tax amount for this bucket.</summary>
    public decimal? TaxAmount { get; set; }

    /// <summary>Gross amount for this bucket.</summary>
    public decimal? GrossAmount { get; set; }

    /// <summary>Tax semantics for this bucket.</summary>
    [JsonConverter(typeof(JsonNumberEnumConverter<DocumentInvoiceTaxSemantics>))]
    public DocumentInvoiceTaxSemantics TaxSemantics { get; set; }

    /// <summary>Additional backend payload retained for forward compatibility.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Data { get; set; } = [];
}
