using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm;

/// <summary>Typed invoice candidate read contract.</summary>
public sealed class ReadDocumentInvoiceCandidateDto
{
    /// <summary>Candidate identity.</summary>
    public Guid Id { get; set; }

    /// <summary>Owning document identity.</summary>
    public Guid DocumentId { get; set; }

    /// <summary>Source extraction identity.</summary>
    public Guid ExtractionId { get; set; }

    /// <summary>Accepted source run number.</summary>
    public int SourceRunNumber { get; set; }

    /// <summary>Accepted source content version.</summary>
    public string? SourceContentVersion { get; set; }

    /// <summary>Candidate kind.</summary>
    public DocumentInvoiceKind Kind { get; set; }

    /// <summary>Current candidate status.</summary>
    public DocumentInvoiceCandidateStatus Status { get; set; }

    /// <summary>Invoice number.</summary>
    public string? InvoiceNumber { get; set; }

    /// <summary>Invoice date.</summary>
    public DateOnly? InvoiceDate { get; set; }

    /// <summary>Invoice due date.</summary>
    public DateOnly? DueDate { get; set; }

    /// <summary>Invoice currency code.</summary>
    public string? Currency { get; set; }

    /// <summary>Net amount.</summary>
    public decimal? NetAmount { get; set; }

    /// <summary>Tax amount.</summary>
    public decimal? TaxAmount { get; set; }

    /// <summary>Gross amount.</summary>
    public decimal? GrossAmount { get; set; }

    /// <summary>Issuer name.</summary>
    public string? IssuerName { get; set; }

    /// <summary>Issuer party identifier.</summary>
    public Guid? IssuerPartyId { get; set; }

    /// <summary>Recipient name.</summary>
    public string? RecipientName { get; set; }

    /// <summary>Recipient party identifier.</summary>
    public Guid? RecipientPartyId { get; set; }

    /// <summary>Stable pending/rejection reason codes.</summary>
    public List<string> ReasonCodes { get; set; } = [];

    /// <summary>True when source extraction changed and explicit reconcile is required.</summary>
    public bool RequiresSourceReconciliation { get; set; }

    /// <summary>Optimistic concurrency row version.</summary>
    public Guid RowVersion { get; set; }

    /// <summary>Candidate lines.</summary>
    public List<ReadDocumentInvoiceCandidateLineDto> Lines { get; set; } = [];

    /// <summary>Candidate tax-breakdown buckets.</summary>
    public List<ReadDocumentInvoiceCandidateTaxBreakdownDto> TaxBreakdowns { get; set; } = [];

    /// <summary>Field-level value lineage/provenance entries.</summary>
    public List<ReadDocumentInvoiceCandidateFieldLineageDto> FieldLineage { get; set; } = [];

    /// <summary>Additional backend payload retained for forward compatibility.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Data { get; set; } = [];
}
