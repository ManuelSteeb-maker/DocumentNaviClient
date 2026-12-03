using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm;

/// <summary>Review-history event kind emitted by extraction review workflows.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DocumentExtractionReviewEventType>))]
public enum DocumentExtractionReviewEventType
{
    /// <summary>A field value was edited.</summary>
    Edited,
    /// <summary>One or more fields were confirmed.</summary>
    Confirmed,
    /// <summary>The extraction was approved.</summary>
    Approved,
    /// <summary>The extraction was rejected.</summary>
    Rejected,
    /// <summary>The extraction was reopened for review.</summary>
    Reopened,
    /// <summary>The category assignment changed.</summary>
    CategoryChanged,
    /// <summary>A decision was produced automatically by the system.</summary>
    SystemDecision,
    /// <summary>A party match candidate was confirmed.</summary>
    PartyMatchConfirmed,
    /// <summary>A party match candidate was rejected.</summary>
    PartyMatchRejected
}

/// <summary>Source that produced a review decision.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DocumentReviewDecisionSource>))]
public enum DocumentReviewDecisionSource
{
    /// <summary>System policy decided automatically.</summary>
    SystemAutomatic,
    /// <summary>Single reviewer decided manually.</summary>
    HumanIndividual,
    /// <summary>Bulk reviewer action decided manually.</summary>
    HumanBulk
}

/// <summary>Chronological review event, aligned with backend ReadDocumentExtractionReviewEventDto.</summary>
public sealed class ReadDocumentExtractionReviewEventDto
{
    /// <summary>Event identity.</summary>
    public Guid Id { get; set; }

    /// <summary>Extraction identifier the event belongs to.</summary>
    public Guid ExtractionId { get; set; }

    /// <summary>Event type describing the review action.</summary>
    public DocumentExtractionReviewEventType? EventType { get; set; }

    /// <summary>Affected field identifier, when the event is field-specific.</summary>
    public Guid? FieldId { get; set; }

    /// <summary>Old field or property value.</summary>
    public string? OldValue { get; set; }

    /// <summary>New field or property value.</summary>
    public string? NewValue { get; set; }

    /// <summary>User identifier that performed the action.</summary>
    public string? UserId { get; set; }

    /// <summary>UTC timestamp of the event.</summary>
    public DateTime At { get; set; }

    /// <summary>Optional event comment.</summary>
    public string? Comment { get; set; }

    /// <summary>Source that produced the decision when available.</summary>
    public DocumentReviewDecisionSource? DecisionSource { get; set; }

    /// <summary>Previous approval status before the event.</summary>
    public DocumentApprovalStatus? PreviousStatus { get; set; }

    /// <summary>New approval status after the event.</summary>
    public DocumentApprovalStatus? NewStatus { get; set; }

    /// <summary>Policy version that generated an automatic decision.</summary>
    public string? PolicyVersion { get; set; }

    /// <summary>Classification confidence used in the decision process.</summary>
    public decimal? ClassificationConfidence { get; set; }

    /// <summary>Classification threshold used in the decision process.</summary>
    public decimal? ClassificationThreshold { get; set; }

    /// <summary>Field confidence threshold used in the decision process.</summary>
    public decimal? FieldConfidenceThreshold { get; set; }

    /// <summary>Rejection reason code when the extraction was rejected.</summary>
    public DocumentRejectionReason? RejectionReasonCode { get; set; }

    /// <summary>Cohort key used for automation readiness tracking.</summary>
    public string? CohortKey { get; set; }

    /// <summary>Additional backend event data retained without losing audit information.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Data { get; set; } = [];
}
