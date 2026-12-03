using System.Text.Json.Serialization;
using DocumentNavi.Models.Crm.DocumentExtraction;

namespace DocumentNavi.Models.Crm;

/// <summary>One item in the document review queue.</summary>
public sealed class DocumentReviewQueueItem
{
    /// <summary>Document identity, not an extraction identity.</summary>
    public Guid DocumentId { get; set; }
    /// <summary>Document title.</summary>
    public string Title { get; set; } = "";
    /// <summary>Original MIME type.</summary>
    public string? ContentType { get; set; }
    /// <summary>Current category name.</summary>
    public string? CategoryName { get; set; }
    /// <summary>Whether the classifier proposed the category.</summary>
    public bool IsCategoryAiSuggested { get; set; }
    /// <summary>Classifier confidence.</summary>
    public decimal? ClassificationConfidence { get; set; }
    /// <summary>Classification outcome emitted by the backend pipeline (Known/Unknown/Ambiguous/Mixed).</summary>
    [JsonConverter(typeof(ClassificationOutcomeJsonConverter))]
    public string? ClassificationOutcome { get; set; }
    /// <summary>Machine-readable classification reason code for diagnostics and localization lookup.</summary>
    public string? ClassificationReasonCode { get; set; }
    /// <summary>True when the classification result is explicitly unknown.</summary>
    public bool IsUnknownClassification { get; set; }
    /// <summary>True when the classification includes mixed outcomes.</summary>
    public bool IsMixedClassification { get; set; }
    /// <summary>Current decision.</summary>
    public DocumentApprovalStatus ApprovalStatus { get; set; }
    /// <summary>Number of uncertain fields.</summary>
    public int LowConfidenceFieldCount { get; set; }
    /// <summary>Number of corrected fields.</summary>
    public int EditedFieldCount { get; set; }
    /// <summary>Extraction timestamp.</summary>
    public DateTimeOffset? ExtractedAt { get; set; }
}
