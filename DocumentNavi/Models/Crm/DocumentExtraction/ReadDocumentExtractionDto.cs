using System.Text.Json.Serialization;
using DocumentNavi.Models.Crm.DocumentExtraction;

namespace DocumentNavi.Models.Crm;

/// <summary>Read model of a document extraction, mirrors the backend ReadDocumentExtractionDto.</summary>
public sealed class ReadDocumentExtractionDto
{
    /// <summary>Identifier of the analyzed document.</summary>
    public Guid DocumentId { get; set; }

    /// <summary>Identifier of the assigned category.</summary>
    public Guid? CategoryId { get; set; }

    /// <summary>Category name proposed by the AI when no existing category matches.</summary>
    public string? SuggestedCategoryName { get; set; }

    /// <summary>Confidence of the category classification, between 0 and 1.</summary>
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

    /// <summary>Business type detected for the document.</summary>
    public DocumentType DetectedType { get; set; }

    /// <summary>Review state of the classification.</summary>
    public DocumentApprovalStatus ApprovalStatus { get; set; }

    /// <summary>Extraction run identifier.</summary>
    public Guid Id { get; set; }

    /// <summary>Monotonically increasing extraction run number for this document.</summary>
    public int RunNumber { get; set; }

    /// <summary>Previous extraction run identifier, when a predecessor exists.</summary>
    public Guid? PreviousExtractionId { get; set; }

    /// <summary>Gets or sets a value indicating whether this is the current extraction run.</summary>
    public bool IsCurrent { get; set; }

    /// <summary>Gets or sets a value indicating whether this run is accepted.</summary>
    public bool IsAccepted { get; set; }

    /// <summary>Name of the extraction provider.</summary>
    public string Provider { get; set; } = string.Empty;

    /// <summary>Provider API version used by this extraction run.</summary>
    public string? ApiVersion { get; set; }

    /// <summary>Provider deployment name used by this extraction run.</summary>
    public string? DeploymentName { get; set; }

    /// <summary>Prompt version used for this extraction run.</summary>
    public string? PromptVersion { get; set; }

    /// <summary>Schema version used for this extraction run.</summary>
    public string? SchemaVersion { get; set; }

    /// <summary>Taxonomy version used for this extraction run.</summary>
    public string? TaxonomyVersion { get; set; }

    /// <summary>Processing configuration version used for this extraction run.</summary>
    public string? ConfigurationVersion { get; set; }

    /// <summary>Classification and routing reason metadata.</summary>
    public string? RoutingReason { get; set; }

    /// <summary>Source document content version used to produce this extraction run.</summary>
    public string SourceContentVersion { get; set; } = string.Empty;

    /// <summary>Stable provider response reference metadata.</summary>
    public string? ProviderResponseReference { get; set; }

    /// <summary>Hash of retained provider response payload, when available.</summary>
    public string? ProviderResponseHash { get; set; }

    /// <summary>Retention cutoff for provider response metadata.</summary>
    public DateTime? ProviderResponseRetainUntil { get; set; }

    /// <summary>Identifier of the model used for the extraction.</summary>
    public string ModelId { get; set; } = string.Empty;

    /// <summary>UTC timestamp of the extraction.</summary>
    public DateTime ExtractedAt { get; set; }

    /// <summary>OCR text of the document, null when no text was recognized.</summary>
    public string? ExtractedText { get; set; }

    /// <summary>Extracted field values.</summary>
    public List<ReadDocumentExtractedFieldDto> Fields { get; set; } = [];
    /// <summary>Optional backend key-value summary fields.</summary>
    public List<ReadDocumentExtractedFieldDto>? KeyValues { get; set; }

    /// <summary>Optional scoped backend field definitions.</summary>
    public List<ReadDocumentFieldDefinitionDto> FieldDefinitions { get; set; } = [];
    /// <summary>Optional processing stages included with includeSteps=true.</summary>
    public List<ReadDocumentProcessingStepDto>? ProcessingSteps { get; set; }
    /// <summary>Identifier of the prebuilt model owning field definitions.</summary>
    public Guid? PrebuiltDocumentModelId { get; set; }
    /// <summary>Unmodified analysis text whose UTF-16 offsets are referenced by field spans.</summary>
    public string? AnalysisContent { get; set; }
    /// <summary>Extraction page dimensions, independent of the viewer's display units.</summary>
    public List<DocumentExtractionPage>? Pages { get; set; }

    /// <summary>Segment identifier for mixed-document packets, when available.</summary>
    public Guid? SegmentId { get; set; }

    /// <summary>Immutable segment boundary version identifier, when available.</summary>
    public Guid? SegmentBoundaryVersionId { get; set; }

    /// <summary>Optimistic concurrency token required for every review mutation.</summary>
    public Guid RowVersion { get; set; }

    /// <summary>Latest rejection reason code, when the extraction is rejected.</summary>
    public DocumentRejectionReason? RejectionReasonCode { get; set; }

    /// <summary>Latest rejection comment, when provided by a reviewer.</summary>
    public string? RejectionComment { get; set; }

    /// <summary>Validation and cross-entity hints applying to this extraction.</summary>
    public List<DocumentReviewHint> Hints { get; set; } = [];

    /// <summary>Historical automatic-approval evaluation for this extraction run, when available.</summary>
    public DocumentAutoApprovalSnapshot? AutoApprovalSnapshot { get; set; }

    /// <summary>Independent financial-readiness state, not extraction approval.</summary>
    public DocumentFinancialReadinessStatus FinancialReadinessStatus { get; set; }

    /// <summary>Machine-readable financial-readiness reason codes.</summary>
    public List<string> FinancialReadinessReasonCodes { get; set; } = [];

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

/// <summary>Automatic-approval eligibility recorded when an extraction run was created.</summary>
public sealed class DocumentAutoApprovalSnapshot
{
    /// <summary>Snapshot schema version.</summary>
    public int Version { get; set; }
    /// <summary>Version of the evaluated policy.</summary>
    public string PolicyVersion { get; set; } = string.Empty;
    /// <summary>Whether the run was eligible for automatic approval.</summary>
    public bool IsEligible { get; set; }
    /// <summary>Classification confidence at evaluation time, when known.</summary>
    public decimal? ClassificationConfidence { get; set; }
    /// <summary>Required classification confidence.</summary>
    public decimal ClassificationThreshold { get; set; }
    /// <summary>Required field confidence.</summary>
    public decimal FieldConfidenceThreshold { get; set; }
    /// <summary>Reasons that prevented automatic approval.</summary>
    public List<DocumentAutoApprovalBlocker> Blockers { get; set; } = [];
}

/// <summary>One historical automatic-approval blocker and its optional field context.</summary>
public sealed class DocumentAutoApprovalBlocker
{
    /// <summary>Stable reason code.</summary>
    public string ReasonCode { get; set; } = string.Empty;
    /// <summary>Optional field validation hint code.</summary>
    public string? HintCode { get; set; }
    /// <summary>Optional field key or path, including missing fields.</summary>
    public string? FieldKey { get; set; }
    /// <summary>Optional related entity identifier, not necessarily an extracted field.</summary>
    public Guid? RelatedEntityId { get; set; }
    /// <summary>Optional confidence recorded for the field.</summary>
    public decimal? Confidence { get; set; }
}
