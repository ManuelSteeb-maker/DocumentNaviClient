using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm;

/// <summary>Review/correction payload for invoice candidates.</summary>
public sealed class ReviewDocumentInvoiceCandidateDto
{
    /// <summary>Candidate identity.</summary>
    public Guid CandidateId { get; set; }

    /// <summary>Optimistic concurrency row version.</summary>
    public Guid RowVersion { get; set; }

    /// <summary>Reviewer decision.</summary>
    [JsonConverter(typeof(JsonNumberEnumConverter<DocumentInvoiceCandidateDecision>))]
    public DocumentInvoiceCandidateDecision Decision { get; set; } = DocumentInvoiceCandidateDecision.Correct;

    /// <summary>Optional corrected invoice kind.</summary>
    [JsonConverter(typeof(JsonNumberEnumConverter<DocumentInvoiceKind>))]
    public DocumentInvoiceKind? Kind { get; set; }

    /// <summary>Optional corrected invoice number.</summary>
    public string? InvoiceNumber { get; set; }

    /// <summary>Optional corrected invoice date.</summary>
    public DateOnly? InvoiceDate { get; set; }

    /// <summary>Optional corrected due date.</summary>
    public DateOnly? DueDate { get; set; }

    /// <summary>Optional corrected currency.</summary>
    public string? Currency { get; set; }

    /// <summary>Optional corrected net amount.</summary>
    public decimal? NetAmount { get; set; }

    /// <summary>Optional corrected tax amount.</summary>
    public decimal? TaxAmount { get; set; }

    /// <summary>Optional corrected gross amount.</summary>
    public decimal? GrossAmount { get; set; }

    /// <summary>Optional corrected issuer name.</summary>
    public string? IssuerName { get; set; }

    /// <summary>Optional corrected issuer party identifier.</summary>
    public Guid? IssuerPartyId { get; set; }

    /// <summary>Optional corrected recipient name.</summary>
    public string? RecipientName { get; set; }

    /// <summary>Optional corrected recipient party identifier.</summary>
    public Guid? RecipientPartyId { get; set; }

    /// <summary>Optional reviewer comment.</summary>
    public string? Comment { get; set; }

    /// <summary>Optional corrected candidate lines.</summary>
    public IReadOnlyList<ReviewDocumentInvoiceCandidateLineDto>? Lines { get; set; }

    /// <summary>Optional corrected tax breakdowns.</summary>
    public IReadOnlyList<ReviewDocumentInvoiceCandidateTaxBreakdownDto>? TaxBreakdowns { get; set; }

    /// <summary>Additional backend payload retained for forward compatibility.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Data { get; set; } = [];
}
