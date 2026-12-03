using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Crm;

/// <summary>Grid row of the extraction list, mirrors the backend ReadDocumentExtractionListDto.</summary>
public sealed class ReadDocumentExtractionListDto
{
    /// <summary>Identifier of the analyzed document, used as the bulk review key.</summary>
    [GridColumn(Visible = false)]
    public Guid DocumentId { get; set; }

    /// <summary>Title of the document.</summary>
    public string DocumentTitle { get; set; } = string.Empty;

    /// <summary>Original file name of the document.</summary>
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>Identifier of the assigned category.</summary>
    [GridColumn(Visible = false)]
    public Guid? CategoryId { get; set; }

    /// <summary>Name of the assigned category.</summary>
    public string? CategoryName { get; set; }

    /// <summary>Category name proposed by the AI when no existing category matches.</summary>
    public string? SuggestedCategoryName { get; set; }

    /// <summary>Confidence of the category classification, between 0 and 1.</summary>
    public decimal? ClassificationConfidence { get; set; }

    /// <summary>Business type detected for the document.</summary>
    public DocumentType DetectedType { get; set; }

    /// <summary>Review state of the classification.</summary>
    public DocumentApprovalStatus ApprovalStatus { get; set; }

    /// <summary>Independent financial-readiness state, not extraction approval.</summary>
    public DocumentFinancialReadinessStatus FinancialReadinessStatus { get; set; }

    /// <summary>Machine-readable financial-readiness reason codes.</summary>
    public List<string> FinancialReadinessReasonCodes { get; set; } = [];

    /// <summary>Identifier of the model used for the extraction.</summary>
    public string ModelId { get; set; } = string.Empty;

    /// <summary>UTC timestamp of the extraction.</summary>
    public DateTime ExtractedAt { get; set; }

    /// <summary>OCR text of the document, null when no text was recognized.</summary>
    public string? ExtractedText { get; set; }

    /// <summary>Extraction-candidate normalized total. This is never posted accounting data.</summary>
    public decimal? TotalAmount { get; set; }

    /// <summary>Explicit ISO currency of the extraction-candidate total.</summary>
    public string? Currency { get; set; }

    /// <summary>Kind of monetary aggregate represented by the extraction fields.</summary>
    public DocumentMonetaryAggregateKind MonetaryAggregateKind { get; set; } = DocumentMonetaryAggregateKind.ExtractionCandidate;

    /// <summary>Availability and kind of accounting value represented by this extraction.</summary>
    public DocumentAccountingValueStatus AccountingValueStatus { get; set; } = DocumentAccountingValueStatus.Unavailable;

    /// <summary>Stable monetary and accounting reason codes.</summary>
    public List<string> MonetaryReasonCodes { get; set; } = [];

    /// <summary>Authoritative posted source total, shown only when explicitly available.</summary>
    public decimal? AuthoritativeTotalAmount { get; set; }

    /// <summary>Currency of the authoritative posted source total.</summary>
    public string? AuthoritativeCurrency { get; set; }
}
