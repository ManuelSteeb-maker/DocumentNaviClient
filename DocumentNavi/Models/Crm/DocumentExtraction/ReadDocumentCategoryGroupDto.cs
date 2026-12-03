namespace DocumentNavi.Models.Crm;

/// <summary>Category aggregate row of the extraction tree, mirrors the backend ReadDocumentCategoryGroupDto.</summary>
public sealed class ReadDocumentCategoryGroupDto
{
    /// <summary>Category identifier, null for the Unclassified group.</summary>
    public Guid? CategoryId { get; set; }

    /// <summary>Category display name.</summary>
    public string CategoryName { get; set; } = string.Empty;

    /// <summary>Business type of the category.</summary>
    public DocumentType DocumentType { get; set; }

    /// <summary>Direction of the category documents.</summary>
    public DocumentDirection Direction { get; set; }

    /// <summary>Whether the category was proposed by AI.</summary>
    public bool IsAiSuggested { get; set; }

    /// <summary>Category review state, null when unclassified.</summary>
    public DocumentApprovalStatus? CategoryApprovalStatus { get; set; }

    /// <summary>Number of matching documents.</summary>
    public int DocumentCount { get; set; }

    /// <summary>Number of documents awaiting review.</summary>
    public int PendingCount { get; set; }

    /// <summary>Average classification confidence, between 0 and 1.</summary>
    public decimal? AverageConfidence { get; set; }

    /// <summary>Sum of normalized document totals, null when currencies are mixed or unknown.</summary>
    public decimal? TotalAmount { get; set; }

    /// <summary>Common currency of the totals.</summary>
    public string? Currency { get; set; }

    /// <summary>UTC timestamp of the most recent extraction.</summary>
    public DateTime LastExtractedAt { get; set; }

    /// <summary>Common extraction model, null when models differ.</summary>
    public string? ModelId { get; set; }

    /// <summary>Kind of monetary aggregate represented by this category group.</summary>
    public DocumentMonetaryAggregateKind MonetaryAggregateKind { get; set; } = DocumentMonetaryAggregateKind.ExtractionCandidate;

    /// <summary>Availability of an authoritative accounting value.</summary>
    public DocumentAccountingValueStatus AccountingValueStatus { get; set; } = DocumentAccountingValueStatus.Unavailable;

    /// <summary>Number of known-currency candidate invoice totals.</summary>
    public int CandidateAmountCount { get; set; }

    /// <summary>Number of candidate totals with missing or invalid currency.</summary>
    public int UnknownCurrencyCount { get; set; }

    /// <summary>One when candidate currencies are mixed, otherwise zero.</summary>
    public int MixedCurrencyCount { get; set; }

    /// <summary>Stable category monetary/report reason codes.</summary>
    public List<string> ReasonCodes { get; set; } = [];

    /// <summary>Authoritative accounting total, currently unavailable unless explicitly integrated.</summary>
    public decimal? AuthoritativeTotalAmount { get; set; }

    /// <summary>Currency of the authoritative accounting total.</summary>
    public string? AuthoritativeCurrency { get; set; }
}
