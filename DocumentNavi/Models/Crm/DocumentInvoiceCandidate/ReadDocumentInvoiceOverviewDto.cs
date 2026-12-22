using System.Text.Json.Serialization;
using Razor.Components.Common;
using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Crm;

/// <summary>Invoice candidate evidence returned by the tenant-scoped overview, not a payment ledger.</summary>
public sealed class ReadDocumentInvoiceOverviewDto : IHasId<Guid>
{
    /// <summary>Candidate identifier.</summary>
    [GridColumn(Visible = false)]
    public Guid Id { get; set; }

    /// <summary>Source document identifier, used for authenticated document access.</summary>
    [GridColumn(DisplayName = "Documents.InvoiceOverview.Document")]
    public Guid DocumentId { get; set; }

    /// <summary>Reported invoice direction; validation alone does not establish tenant payment direction.</summary>
    [GridColumn(DisplayName = "Documents.InvoiceOverview.ReportedDirection", Translate = true)]
    public DocumentInvoiceKind Kind { get; set; }

    /// <summary>Candidate review status, not payment status.</summary>
    [GridColumn(DisplayName = "Documents.InvoiceOverview.ValidationStatus", Translate = true)]
    public DocumentInvoiceCandidateStatus Status { get; set; }

    /// <summary>Nullable invoice number.</summary>
    [GridColumn(DisplayName = "Documents.InvoiceOverview.InvoiceNumber")]
    public string? InvoiceNumber { get; set; }

    /// <summary>Issuer name; for reported incoming direction this is the reported counterparty.</summary>
    [GridColumn(DisplayName = "Documents.InvoiceOverview.Issuer")]
    public string? IssuerName { get; set; }

    /// <summary>Optional confirmed issuer identifier; a name alone does not establish identity.</summary>
    [GridColumn(Visible = false)]
    public Guid? IssuerPartyId { get; set; }

    /// <summary>Recipient name; for reported outgoing direction this is the reported counterparty.</summary>
    [GridColumn(DisplayName = "Documents.InvoiceOverview.Recipient")]
    public string? RecipientName { get; set; }

    /// <summary>Optional confirmed recipient identifier.</summary>
    [GridColumn(Visible = false)]
    public Guid? RecipientPartyId { get; set; }

    /// <summary>Nullable calendar date, represented at midnight for the framework date-filter control.</summary>
    [GridColumn(DisplayName = "Documents.InvoiceOverview.InvoiceDate")]
    public DateTime? InvoiceDate { get; set; }

    /// <summary>Nullable due date; does not establish an unpaid overdue invoice.</summary>
    [GridColumn(DisplayName = "Documents.InvoiceOverview.DueDate")]
    public DateTime? DueDate { get; set; }

    /// <summary>Nullable net amount; pending or stale values are not reliable financial data.</summary>
    [GridColumn(Visible = true, DisplayName = "Documents.InvoiceOverview.NetAmount")]
    public decimal? NetAmount { get; set; }

    /// <summary>Nullable tax amount.</summary>
    [GridColumn(Visible = true, DisplayName = "Documents.InvoiceOverview.TaxAmount")]
    public decimal? TaxAmount { get; set; }

    /// <summary>Nullable gross amount, not an outstanding balance.</summary>
    [GridColumn(DisplayName = "Documents.InvoiceOverview.GrossAmount")]
    public decimal? GrossAmount { get; set; }

    /// <summary>Nullable currency code, never inferred.</summary>
    [GridColumn(DisplayName = "Documents.InvoiceOverview.Currency")]
    public string? Currency { get; set; }

    /// <summary>True when source changes invalidate reliance, even for a validated candidate.</summary>
    [GridColumn(DisplayName = "Documents.InvoiceOverview.RequiresSourceReconciliation")]
    public bool RequiresSourceReconciliation { get; set; }

    /// <summary>Source extraction identifier.</summary>
    [GridColumn(Visible = false)]
    public Guid ExtractionId { get; set; }

    /// <summary>Source extraction run.</summary>
    [GridColumn(Visible = false, DisplayName = "Documents.InvoiceOverview.SourceRunNumber")]
    public int SourceRunNumber { get; set; }

    /// <summary>Source content version.</summary>
    [GridColumn(Visible = false, DisplayName = "Documents.InvoiceOverview.SourceContentVersion")]
    public string SourceContentVersion { get; set; } = "";

    /// <summary>Source extraction review status, not financial or payment approval.</summary>
    [GridColumn(Visible = true, DisplayName = "Documents.InvoiceOverview.SourceApprovalStatus")]
    [JsonConverter(typeof(JsonStringEnumConverter<DocumentApprovalStatus>))]
    public DocumentApprovalStatus SourceApprovalStatus { get; set; }

    /// <summary>Whether the source extraction was approved automatically or manually, independent of candidate validation and payment.</summary>
    [GridColumn(Visible = true, DisplayName = "Documents.InvoiceOverview.IsReviewed")]
    public bool IsReviewed { get; set; }
}
