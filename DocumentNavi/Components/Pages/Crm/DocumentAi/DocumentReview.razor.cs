using DocumentNavi.Services.Crm;
using DocumentNavi.Services.Documents;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Razor.Components.Review;
using Razor.Cqrs;
using Razor.Http;
using Razor.SignalR;
using System.Net;
using System.Text.Json;
using DocumentNavi.Models.Crm;
using DocumentNavi.Models.Crm.DocumentExtraction;
using DocumentNavi.Models.Crm.DocumentReview;
using DocumentNavi.Services.Documents;

namespace DocumentNavi.Components.Pages.Crm.DocumentAi;

/// <summary>Admin-only, versioned document review orchestration using the existing framework transports.</summary>
public partial class DocumentReview
{
    /// <summary>Typed meaning of a document relationship.</summary>
    public enum DocumentRelationshipKind { References = 0, Reminds = 1, Corrects = 2, Refunds = 3, Settles = 4, Supersedes = 5, Supports = 6 }
    /// <summary>Lifecycle status of a document relationship.</summary>
    public enum DocumentRelationshipStatus
    {
        Proposed = 0,
        Confirmed = 1,
        Rejected = 2,
        HandoffPending = 3,
        HandoffDelivered = 4,
        HandoffFailed = 5,
        HandoffReconciled = 6
    }
    /// <summary>Decision for reviewing a document relationship.</summary>
    public enum DocumentRelationshipDecision { Confirm = 0, Reject = 1 }
    /// <summary>Kind of endpoint participating in a document relationship.</summary>
    public enum DocumentRelationshipEndpointKind { Document = 0, InvoiceCandidate = 1, Payment = 2, Allocation = 3, DocumentRecord = 4, Case = 5 }
    /// <summary>Typed kind of a related document record.</summary>
    public enum DocumentRecordKind { Reminder = 0, TaxAssessment = 1, CreditNote = 2, Refund = 3, GermanSelfBillingGutschrift = 4, Correction = 5 }
    /// <summary>Lifecycle status of a related document record.</summary>
    public enum DocumentRecordStatus { Proposed = 0, Confirmed = 1, Rejected = 2, Superseded = 3, Cancelled = 4 }
    /// <summary>Direction of a related document record.</summary>
    public enum DocumentRecordDirection { Unknown = 0, Incoming = 1, Outgoing = 2 }

    /// <summary>Evidence source mode used by the review center panel.</summary>
    public enum ReviewEvidenceSourceMode { OriginalDocument = 0, XmlEvidence = 1, TextEvidence = 2 }

    private enum ReviewRunSelectionKind { Current = 0, Accepted = 1, Historical = 2 }

    private enum ReviewRunFieldDiffKind { Added = 0, Changed = 1, Missing = 2 }

    private sealed class ReviewRunOption
    {
        public string Key { get; init; } = string.Empty;
        public ReviewRunSelectionKind Kind { get; init; }
        public Guid? ExtractionId { get; init; }
        public int? RunNumber { get; init; }
        public bool IsCurrent { get; init; }
        public bool IsAccepted { get; init; }
        public string? SourceContentVersion { get; init; }
        public DateTime? ExtractedAtUtc { get; init; }
        public string? Provider { get; init; }
        public bool IsReadOnly { get; init; }
        public bool UnknownProvenance { get; init; }
    }

    private sealed class ReviewRunFieldDiff
    {
        public string FieldKey { get; init; } = string.Empty;
        public string LabelKey { get; init; } = string.Empty;
        public ReviewRunFieldDiffKind Kind { get; init; }
        public string? BaseValue { get; init; }
        public string? BaseNormalizedValue { get; init; }
        public string? ComparedValue { get; init; }
        public string? ComparedNormalizedValue { get; init; }
        public string? BaseSourceContentVersion { get; init; }
        public string? ComparedSourceContentVersion { get; init; }
    }

    /// <summary>UI model for review checks displayed in a dialog.</summary>
    public sealed class ReviewCheckDialogItem
    {
        /// <summary>Visual severity for the check row.</summary>
        public Severity Severity { get; init; }
        /// <summary>Localized check text.</summary>
        public string Text { get; init; } = string.Empty;
    }

    /// <summary>UI model for run comparison rows displayed in a dialog.</summary>
    public sealed class ReviewComparisonDialogItem
    {
        /// <summary>Color representing the diff kind.</summary>
        public Color DiffColor { get; init; }
        /// <summary>Localized diff type label.</summary>
        public string DiffTypeText { get; init; } = string.Empty;
        /// <summary>Localized field label.</summary>
        public string FieldLabel { get; init; } = string.Empty;
        /// <summary>Primary/base run value text.</summary>
        public string BaseValueText { get; init; } = string.Empty;
        /// <summary>Compared run value text.</summary>
        public string ComparedValueText { get; init; } = string.Empty;
        /// <summary>Source content version text row.</summary>
        public string SourceVersionText { get; init; } = string.Empty;
    }

    /// <summary>UI model for a single history entry rendered in the history dialog.</summary>
    public sealed class ReviewHistoryDialogEntry
    {
        /// <summary>Localized lines for this history entry.</summary>
        public IReadOnlyList<string> Lines { get; init; } = [];
    }

    private enum DocumentSegmentStatus { PendingReview = 0, Confirmed = 1, MixedReview = 2 }

    private enum DocumentSegmentOverlapState { None = 0, Warning = 1 }

    private sealed class ReadDocumentSegmentBoundaryDto
    {
        public int StartPage { get; set; }
        public int EndPage { get; set; }
    }

    private sealed class ReadDocumentSegmentBoundaryVersionDto
    {
        public Guid Id { get; set; }
        public int StartPage { get; set; }
        public int EndPage { get; set; }
        public string? Comment { get; set; }
        public DateTimeOffset? At { get; set; }
        public string? By { get; set; }
    }

    private sealed class ReadDocumentSegmentReviewEventDto
    {
        public Guid Id { get; set; }
        public string? EventType { get; set; }
        public string? Actor { get; set; }
        public DateTimeOffset? At { get; set; }
        public string? Comment { get; set; }
        public string? ReasonCode { get; set; }
        public Guid? SegmentBoundaryVersionId { get; set; }
        public int? SourceRunNumber { get; set; }
    }

    private sealed class ReadDocumentSegmentDto
    {
        public Guid Id { get; set; }
        public Guid DocumentId { get; set; }
        public int SegmentNumber { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public DocumentSegmentStatus Status { get; set; }
        public DocumentSegmentOverlapState OverlapState { get; set; }
        public bool IsMixedPacketCandidate { get; set; }
        public bool HasBoundaryWarning { get; set; }
        public string? SourceReference { get; set; }
        public Guid CurrentBoundaryVersionId { get; set; }
        public ReadDocumentSegmentBoundaryDto? CurrentBoundary { get; set; }
        public List<ReadDocumentSegmentBoundaryVersionDto> BoundaryVersions { get; set; } = [];
        public Guid RowVersion { get; set; }
    }

    private sealed class ReadDocumentSegmentsResultDto
    {
        public Guid DocumentId { get; set; }
        public bool HasOverlapWarning { get; set; }
        public bool HasMixedReviewState { get; set; }
        public List<ReadDocumentSegmentDto> Segments { get; set; } = [];
    }

    private sealed class ReviewDocumentSegmentBoundaryDto
    {
        public int StartPage { get; set; }
        public int EndPage { get; set; }
        public string? Comment { get; set; }
        public Guid RowVersion { get; set; }
    }

    /// <summary>Immutable relationship review event returned by Story 150.</summary>
    public sealed class ReadDocumentRelationshipReviewEventDto
    {
        public Guid Id { get; set; }
        public string ActorUserId { get; set; } = string.Empty;
        public DocumentRelationshipDecision Decision { get; set; }
        public DocumentRelationshipStatus PreviousStatus { get; set; }
        public DocumentRelationshipStatus NewStatus { get; set; }
        public DateTimeOffset At { get; set; }
        public string? Comment { get; set; }
    }

    /// <summary>Read model for a typed document relationship.</summary>
    public sealed class ReadDocumentRelationshipDto
    {
        public Guid Id { get; set; }
        public string IdempotencyKey { get; set; } = string.Empty;
        public DocumentRelationshipEndpointKind SourceEntityKind { get; set; }
        public Guid SourceEntityId { get; set; }
        public DocumentRelationshipEndpointKind TargetEntityKind { get; set; }
        public Guid TargetEntityId { get; set; }
        public DocumentRelationshipKind Kind { get; set; }
        public DocumentRelationshipStatus Status { get; set; }
        public IReadOnlyList<string> ReasonCodes { get; set; } = [];
        public string SourceProvenanceJson { get; set; } = string.Empty;
        public DateOnly? EffectiveDate { get; set; }
        public Guid RowVersion { get; set; }
        public string? AccountingExternalReference { get; set; }
        public DateTimeOffset? AccountingLastConfirmedAt { get; set; }
        public string? AccountingFailureCode { get; set; }
        public string? AccountingFailureComment { get; set; }
        public IReadOnlyList<ReadDocumentRelationshipReviewEventDto> ReviewEvents { get; set; } = [];
    }

    /// <summary>Request model for confirming or rejecting a typed relationship.</summary>
    public sealed class ReviewDocumentRelationshipDto
    {
        public Guid RowVersion { get; set; }
        public DocumentRelationshipDecision Decision { get; set; }
        public string? Comment { get; set; }
    }

    /// <summary>Immutable lifecycle review event for a typed related record.</summary>
    public sealed class ReadDocumentRelatedRecordReviewEventDto
    {
        public Guid Id { get; set; }
        public string ActorUserId { get; set; } = string.Empty;
        public DocumentRecordStatus PreviousStatus { get; set; }
        public DocumentRecordStatus NewStatus { get; set; }
        public DateTimeOffset At { get; set; }
        public string? Comment { get; set; }
    }

    /// <summary>Read model for a typed related document record.</summary>
    public sealed class ReadDocumentRelatedRecordDto
    {
        /// <summary>
        /// Gets or sets the unique identifier.
        /// </summary>
        public Guid Id { get; set; }
        public string IdempotencyKey { get; set; } = string.Empty;
        public Guid DocumentId { get; set; }
        public Guid? ExtractionId { get; set; }
        public int? SourceRunNumber { get; set; }
        public string SourceContentVersion { get; set; } = string.Empty;
        public DocumentRecordKind Kind { get; set; }
        public DocumentRecordStatus Status { get; set; }
        public DocumentRecordDirection Direction { get; set; }
        public string? ReferenceNumber { get; set; }
        public DateOnly? RecordDate { get; set; }
        public DateOnly? DueDate { get; set; }
        public string? Currency { get; set; }
        public decimal? Amount { get; set; }
        public Guid? InvoiceCandidateId { get; set; }
        public IReadOnlyList<string> ReasonCodes { get; set; } = [];
        public string SourceProvenanceJson { get; set; } = string.Empty;
        public bool RequiresTaxReview { get; set; }
        public Guid RowVersion { get; set; }
        public IReadOnlyList<ReadDocumentRelatedRecordReviewEventDto> ReviewEvents { get; set; } = [];
    }

    /// <summary>Request model for reviewing a typed related record.</summary>
    public sealed class ReviewDocumentRelatedRecordDto
    {
        public Guid RowVersion { get; set; }
        public DocumentRecordStatus Status { get; set; }
        public DocumentRecordDirection? Direction { get; set; }
        public string? ReferenceNumber { get; set; }
        public string? Comment { get; set; }
    }

    /// <summary>Document selected in the server-owned queue; empty opens its first item.</summary>
    [Parameter]
    public Guid DocumentId { get; set; }
    /// <summary>Server queue facet, parsed case-insensitively and defaulting to Pending.</summary>
    [SupplyParameterFromQuery(Name = "facet")]
    public string? Facet { get; set; }
    /// <summary>Optional existing extraction job whose group this page can observe.</summary>
    [SupplyParameterFromQuery(Name = "jobId")]
    public Guid? JobId { get; set; }

    /// <summary>Optional return path that restores source workspace context.</summary>
    [SupplyParameterFromQuery(Name = "returnUrl")]
    public string? ReturnUrl { get; set; }

    [Inject] private ICqrsDataProvider Cqrs { get; set; } = default!;
    [Inject] private IApiExceptionNotifier ApiErrors { get; set; } = default!;
    [Inject] private ISignalRClientManager SignalR { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private IDialogService Dialogs { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private IConfiguration Configuration { get; set; } = default!;
    [Inject] private DocumentReviewQueueState ReviewQueue { get; set; } = default!;
    [Inject] private DocumentWorkspaceContextState WorkspaceContext { get; set; } = default!;
    [Inject] private IAiCategoryProposalClient ProposalClient { get; set; } = default!;
    [Inject] private IDocumentReviewGraphQlClient GraphQlReviewClient { get; set; } = default!;
    [Inject] private ILogger<DocumentReview> Logger { get; set; } = default!;

    private const string SettingName = "Documents.Review.AutoAdvance";
    private readonly CancellationTokenSource lifetime = new();
    private readonly SemaphoreSlim requestLock = new(1, 1);
    private readonly List<IDisposable> hubHandlers = [];
    private ReviewWorkspace<DocumentReviewQueueItem>? workspace;
    private Razor.Components.TreeList.TreeList<ReadDocumentExtractedFieldDto>? lineItemsTree;
    private ReadDocumentExtractionDto? extraction;
    private JsonElement? graphQlReview;
    private bool graphQlReviewLoaded;
    private bool graphQlLoading;
    private string? graphQlError;
    private List<ReadDocumentCategoryDto> categories = [];
    private List<DocumentReviewQueueItem> queue = [];
    private List<ReadDocumentExtractionReviewEventDto> history = [];
    private ReadDocumentPartyMatchesResultDto? partyMatches;
    private bool partyMatchesLoading;
    private string? partyMatchesError;
    private IReadOnlyList<ReadDocumentInvoiceCandidateDto> invoiceCandidates = [];
    private bool invoiceCandidatesLoading;
    private string? invoiceCandidatesError;
    private HttpStatusCode? invoiceCandidatesErrorStatus;
    private Guid? selectedInvoiceCandidateId;
    private readonly ReviewDocumentInvoiceCandidateDto invoiceCandidateEdit = new();
    private bool isSubmitting;
    private string? conflictReason;
    private IReadOnlyList<string> validationReasonCodes = [];
    private ReadDocumentInvoiceCandidateDto? lastSavedCandidate;
    private IReadOnlyList<ReviewQueueFacet> facets = [];
    private IReadOnlyList<ReadDocumentRelationshipDto> documentRelationships = [];
    private IReadOnlyList<ReadDocumentRelatedRecordDto> documentRelatedRecords = [];
    private bool relationshipsLoading;
    private bool relatedRecordsLoading;
    private string? relationshipsError;
    private string? relatedRecordsError;
    private string? relationshipReviewComment;
    private string? relatedRecordReviewComment;
    private bool story150ReviewBusy;

    private ReadDocumentInvoiceCandidateDto? CurrentInvoiceCandidate => selectedInvoiceCandidateId is { } id

        ? invoiceCandidates.FirstOrDefault(c => c.Id == id)
        : invoiceCandidates.FirstOrDefault(c => c.DocumentId == DocumentId);
    private bool HasInvoiceCandidateRowVersion => CurrentInvoiceCandidate?.RowVersion != Guid.Empty;
    private bool IsSubmittingInvoiceCandidate => isSubmitting;
    private string? InvoiceCandidateConflictReason => conflictReason;
    private IReadOnlyList<string> InvoiceCandidateValidationReasonCodes => validationReasonCodes;
    private ReadDocumentInvoiceCandidateDto? LastSavedInvoiceCandidate => lastSavedCandidate;

    private void SyncInvoiceCandidateEdit(ReadDocumentInvoiceCandidateDto candidate)
    {
        selectedInvoiceCandidateId = candidate.Id;
        lastSavedCandidate = candidate;
        validationReasonCodes = candidate.ReasonCodes;
        invoiceCandidateEdit.CandidateId = candidate.Id;
        invoiceCandidateEdit.RowVersion = candidate.RowVersion;
        invoiceCandidateEdit.Decision = DocumentInvoiceCandidateDecision.Correct;
        invoiceCandidateEdit.Kind = candidate.Kind;
        invoiceCandidateEdit.InvoiceNumber = candidate.InvoiceNumber;
        invoiceCandidateEdit.InvoiceDate = candidate.InvoiceDate;
        invoiceCandidateEdit.DueDate = candidate.DueDate;
        invoiceCandidateEdit.Currency = candidate.Currency;
        invoiceCandidateEdit.NetAmount = candidate.NetAmount;
        invoiceCandidateEdit.TaxAmount = candidate.TaxAmount;
        invoiceCandidateEdit.GrossAmount = candidate.GrossAmount;
        invoiceCandidateEdit.IssuerName = candidate.IssuerName;
        invoiceCandidateEdit.IssuerPartyId = candidate.IssuerPartyId;
        invoiceCandidateEdit.RecipientName = candidate.RecipientName;
        invoiceCandidateEdit.RecipientPartyId = candidate.RecipientPartyId;
        invoiceCandidateEdit.Lines = MapReviewLines(candidate.Lines);
        invoiceCandidateEdit.TaxBreakdowns = MapReviewTaxBreakdowns(candidate.TaxBreakdowns);
    }

    private void ApplyInvoiceCandidateResult(ReadDocumentInvoiceCandidateDto candidate)
    {
        invoiceCandidatesError = null;
        invoiceCandidatesErrorStatus = null;
        conflictReason = null;
        var existing = invoiceCandidates.FirstOrDefault(c => c.Id == candidate.Id);
        invoiceCandidates = existing is null
            ? [.. invoiceCandidates, candidate]
            : [.. invoiceCandidates.Select(c => c.Id == candidate.Id ? candidate : c)];
        selectedInvoiceCandidateId = candidate.Id;
        SyncInvoiceCandidateEdit(candidate);
    }

    private async Task<IReadOnlyList<ReadDocumentInvoiceCandidateDto>?> LoadInvoiceCandidatesAsync(Guid documentId)
    {
        invoiceCandidatesLoading = true;
        invoiceCandidatesError = null;
        invoiceCandidatesErrorStatus = null;
        try
        {
            return await SendAsync<List<ReadDocumentInvoiceCandidateDto>>($"api/DocumentInvoiceCandidates/document/{documentId}", HttpMethod.Get) ?? [];
        }
        catch (ReviewRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.NotFound)
        {
            return [];
        }
        catch (ReviewRequestException ex)
        {
            SetInvoiceCandidatesError(ex.Error);
            return null;
        }
        catch (Exception) when (!disposed)
        {
            invoiceCandidatesErrorStatus = null;
            invoiceCandidatesError = LanguageService.T("Documents.Review.RequestFailed");
            return null;
        }
        finally { invoiceCandidatesLoading = false; }
    }

    private void SetInvoiceCandidatesError(ApiErrorResponse error)
    {
        invoiceCandidatesErrorStatus = Enum.IsDefined(typeof(HttpStatusCode), error.Status) ? (HttpStatusCode)error.Status : null;
        invoiceCandidatesError = invoiceCandidatesErrorStatus switch
        {
            HttpStatusCode.Forbidden => LanguageService.T("Documents.Review.InvoiceCandidates.Forbidden"),
            HttpStatusCode.NotFound => LanguageService.T("Documents.Review.InvoiceCandidates.NotFound"),
            HttpStatusCode.Conflict => LanguageService.T("Documents.Review.InvoiceCandidates.Conflict"),
            _ => ErrorText(error)
        };
        if (invoiceCandidatesErrorStatus == HttpStatusCode.Conflict)
            conflictReason = ErrorText(error);
    }

    private Severity InvoiceCandidatesErrorSeverity => invoiceCandidatesErrorStatus == HttpStatusCode.Conflict ? Severity.Warning : Severity.Error;

    private async Task ReloadInvoiceCandidatesAsync(Guid preferredCandidateId)
    {
        var updated = await LoadInvoiceCandidatesAsync(DocumentId);
        if (updated is null) return;
        var refreshed = updated.FirstOrDefault(c => c.DocumentId == DocumentId && c.Id == preferredCandidateId)
            ?? updated.FirstOrDefault(c => c.DocumentId == DocumentId);
        if (refreshed is null)
        {
            invoiceCandidates = [];
            selectedInvoiceCandidateId = null;
            lastSavedCandidate = null;
            validationReasonCodes = [];
            return;
        }
        invoiceCandidates = updated;
        ApplyInvoiceCandidateResult(refreshed);
    }

    private bool CanManageInvoiceCandidates => CanReview && !busy && !loading
        && extraction is { IsAccepted: true, ApprovalStatus: DocumentApprovalStatus.Approved };
    private bool CanCreateInvoiceCandidate => CanManageInvoiceCandidates;
    private bool CanReconcileInvoiceCandidate => CanManageInvoiceCandidates && CurrentInvoiceCandidate?.RequiresSourceReconciliation == true;
    private bool CanReviewInvoiceCandidate => CanManageInvoiceCandidates && CurrentInvoiceCandidate is not null;
    private bool CanRetryInvoiceCandidateLoad => CanReview && !busy && !loading && extraction is not null;

    private string InvoiceStatusText(DocumentInvoiceCandidateStatus status)
    {
        var key = $"Documents.InvoiceCandidate.Status.{status}";
        var text = LanguageService.T(key);
        return string.Equals(text, key, StringComparison.Ordinal) ? status.ToString() : text;
    }

    private string InvoiceKindText(DocumentInvoiceKind kind) => kind.ToString();
    private string InvoiceReasonText(string reasonCode) => reasonCode;
    private static bool HasReasonCode(IEnumerable<string>? reasonCodes, params string[] candidates) =>
        reasonCodes?.Any(reason => candidates.Any(candidate => reason.Contains(candidate, StringComparison.OrdinalIgnoreCase))) == true;


    private static IReadOnlyList<ReviewDocumentInvoiceCandidateLineDto>? MapReviewLines(IEnumerable<ReadDocumentInvoiceCandidateLineDto>? source)
    {
        if (source is null) return null;
        var lines = source.Select(l => new ReviewDocumentInvoiceCandidateLineDto
        {
            Position = l.Position,
            Description = l.Description,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            NetAmount = l.NetAmount,
            TaxAmount = l.TaxAmount,
            GrossAmount = l.GrossAmount,
            TaxRatePercent = l.TaxRatePercent,
            TaxSemantics = l.TaxSemantics
        }).ToList();
        return lines;
    }

    private static IReadOnlyList<ReviewDocumentInvoiceCandidateTaxBreakdownDto>? MapReviewTaxBreakdowns(IEnumerable<ReadDocumentInvoiceCandidateTaxBreakdownDto>? source)
    {
        if (source is null) return null;
        var taxBreakdowns = source.Select(t => new ReviewDocumentInvoiceCandidateTaxBreakdownDto
        {
            Category = t.Category,
            TaxRatePercent = t.TaxRatePercent,
            NetAmount = t.NetAmount,
            TaxAmount = t.TaxAmount,
            GrossAmount = t.GrossAmount,
            TaxSemantics = t.TaxSemantics
        }).ToList();
        return taxBreakdowns;
    }

    private static Color InvoiceStatusColor(DocumentInvoiceCandidateStatus status) => status switch
    {
        DocumentInvoiceCandidateStatus.Validated => Color.Success,
        DocumentInvoiceCandidateStatus.Rejected => Color.Error,
        DocumentInvoiceCandidateStatus.Superseded => Color.Default,
        _ => Color.Warning
    };

    private IReadOnlyList<Razor.Components.DocumentViewer.DocumentOverlay> overlays = [];
    private IReadOnlyList<Razor.Components.HighlightedTextView.TextHighlight> highlights = [];
    private IReadOnlyDictionary<Guid, Guid?> parents = new Dictionary<Guid, Guid?>();
    private IReadOnlyDictionary<Guid, ReadDocumentFieldDefinitionDto?> fieldDefinitions = new Dictionary<Guid, ReadDocumentFieldDefinitionDto?>();
    private IReadOnlyList<ReadDocumentExtractedFieldDto> orderedFields = [];
    private DocumentReviewNeighbours? neighbours;
    private Guid? categoryId;
    private string? selectedFieldKey;
    private DocumentReviewFacet activeFacet = DocumentReviewFacet.Pending;
    private int page = 1, totalPages, queueTotal;
    private bool loading, busy, dirty, disposed, initialized, autoAdvance, hideConfirmedFields = true;
    private bool hubInitialized;
    private ReviewEvidenceSourceMode sourceMode = ReviewEvidenceSourceMode.OriginalDocument;
    private bool pendingSelectedFieldScroll;
    private IReadOnlyList<string> pendingSelectedFieldAncestorKeys = [];
    private Guid loadedDocumentId, settingId;
    private string? errorMessage, requestEndpoint;
    private ApiErrorResponse? requestError;
    private ISignalRHubClient? hub;
    private Guid? subscribedJobId;
    private IJSObjectReference? shortcutModule;
    private DotNetObjectReference<DocumentReview>? shortcutReference;
    private Dictionary<Guid, (string Value, string? Normalized)> originalValues = [];
    private Guid? originalCategoryId;
    private string? originalSuggestedCategoryName;
    private int documentLoadGeneration;
    private IReadOnlyList<AiCategoryProposalDto> proposals = [];
    private Guid? dismissedProposalId;
    private IReadOnlyList<ReviewRunOption> runOptions = [];
    private IReadOnlyList<ReadDocumentExtractionDto> historicalRuns = [];
    private IReadOnlyList<ReviewRunFieldDiff> runDiffs = [];
    private ReadDocumentExtractionDto? acceptedExtraction;
    private ReadDocumentExtractionDto? comparedExtraction;
    private string selectedPrimaryRunKey = "current";
    private string selectedComparedRunKey = "accepted";
    private bool runSelectionLoading;
    private string? runSelectionError;
    private DateTimeOffset? lastRemoteUpdateAt;
    private ReadDocumentSegmentsResultDto? segmentResult;
    private IReadOnlyList<ReadDocumentSegmentDto> segments = [];
    private IReadOnlyList<ReadDocumentSegmentReviewEventDto> segmentHistory = [];
    private Guid? selectedSegmentId;
    private bool segmentLoading;
    private bool segmentBusy;
    private string? segmentError;
    private int? segmentDraftStartPage;
    private int? segmentDraftEndPage;
    private string? segmentDraftComment;
    private AiCategoryProposalDto? CurrentProposal =>
        proposals.FirstOrDefault(p => p.Id != dismissedProposalId
            && string.Equals(p.Name, extraction?.SuggestedCategoryName, StringComparison.OrdinalIgnoreCase));
    private ReviewRunOption? SelectedPrimaryRunOption => runOptions.FirstOrDefault(option => option.Key == selectedPrimaryRunKey);
    private ReviewRunOption? SelectedComparedRunOption => runOptions.FirstOrDefault(option => option.Key == selectedComparedRunKey);
    private ReadDocumentExtractionDto? SelectedPrimaryRunExtraction => ResolveRunExtraction(selectedPrimaryRunKey);
    private ReadDocumentExtractionDto? SelectedComparedRunExtraction => ResolveRunExtraction(selectedComparedRunKey);
    private ReadDocumentSegmentDto? SelectedSegment => selectedSegmentId is { } id ? segments.FirstOrDefault(s => s.Id == id) : null;
    private bool HasSegments => segments.Count > 0;
    private bool HasSegmentWarnings => segmentResult?.HasOverlapWarning == true || segmentResult?.HasMixedReviewState == true || segments.Any(s => s.HasBoundaryWarning || s.OverlapState == DocumentSegmentOverlapState.Warning);

    private bool CanReview { get; set; }
    private bool HasLoadedDocument => DocumentId != Guid.Empty && loadedDocumentId == DocumentId && extraction?.DocumentId == DocumentId;
    private bool Locked => loading || !HasLoadedDocument || extraction?.ApprovalStatus != DocumentApprovalStatus.Pending;
    private bool HasXmlEvidence => extraction?.Fields.Any(f => !string.IsNullOrWhiteSpace(f.XmlPath)) == true;
    private bool HasTextEvidence => !string.IsNullOrWhiteSpace(extraction?.AnalysisContent) || !string.IsNullOrWhiteSpace(extraction?.ExtractedText);
    private ReviewEvidenceSourceMode EffectiveSourceMode => sourceMode switch
    {
        ReviewEvidenceSourceMode.XmlEvidence when HasXmlEvidence => ReviewEvidenceSourceMode.XmlEvidence,
        ReviewEvidenceSourceMode.TextEvidence when HasTextEvidence => ReviewEvidenceSourceMode.TextEvidence,
        _ => ReviewEvidenceSourceMode.OriginalDocument
    };
    private const decimal LowConfidenceThreshold = .85m;
    private decimal ApprovalLowConfidenceThreshold => Math.Clamp(Configuration.GetValue("DocumentProcessing:LowConfidenceThreshold", .85m), 0, 1);
    private bool RequireConfirmation => Configuration.GetValue("DocumentProcessing:RequireLowConfidenceConfirmation", false);
    private ReadDocumentCategoryDto? CurrentCategory => categories.FirstOrDefault(c => c.Id == categoryId);
    private DocumentReviewQueueItem? CurrentQueueItem => queue.FirstOrDefault(d => d.DocumentId == DocumentId);
    private string CurrentCategoryName => CurrentCategory?.Name ?? extraction?.SuggestedCategoryName ?? CurrentQueueItem?.CategoryName ?? LanguageService.T("Documents.Review.NoCategory");
    private string? ClassificationPromptKey => extraction is null ? null : ClassificationPromptKeyFor(extraction.IsUnknownClassification, extraction.IsMixedClassification, extraction.ClassificationOutcome);
    private ReadDocumentExtractedFieldDto? SelectedField => extraction?.Fields.FirstOrDefault(f => DocumentReviewMapping.Key(f) == selectedFieldKey);
    private IReadOnlyCollection<ReadDocumentExtractedFieldDto> SelectedTreeFields => SelectedField is { } selected ? [selected] : [];
    private int PendingCount => facets.FirstOrDefault(f => Equals(f.Key, DocumentReviewFacet.Pending))?.Count ?? 0;
    private IReadOnlyList<ReviewQueueFacet> visibleFacets => [.. facets.Where(f => f.Count > 0)];
    private bool CategorySelectionChanged => categoryId != originalCategoryId;
    private bool CanApprove => CanReview && !busy && extraction is not null && !Locked && ApprovalBlockKey == "Documents.Review.ApproveReady";
    private IReadOnlyList<ReadDocumentPartyMatchDto> PartyCandidates => partyMatches?.Matches ?? [];
    private bool CanReviewPartyMatches => CanReview && !busy && !loading && extraction is not null && !partyMatchesLoading;
    private string ApprovalBlockKey => Locked ? "Documents.Review.Locked" :
        CurrentCategory is null ? "Documents.Review.CategoryRequired" :
        !CurrentCategory.IsActive || CurrentCategory.IsDeleted || CurrentCategory.ApprovalStatus != DocumentApprovalStatus.Approved ? "Documents.Review.CategoryNotApproved" :
        CategorySelectionChanged ? "Documents.Review.SaveCategoryBeforeApprove" :
        RequireConfirmation && extraction!.Fields.Any(f => !f.IsConfirmed && !IsEdited(f)
            && (f.Confidence is null || f.Confidence < ApprovalLowConfidenceThreshold)) ? "Documents.Review.ConfirmLowConfidenceFields" :
        "Documents.Review.ApproveReady";
    // private IEnumerable<ReadDocumentExtractedFieldDto> RootFields => OrderedFields.Where(f => parents.GetValueOrDefault(f.Id) is null);
    private IEnumerable<ReadDocumentExtractedFieldDto> OrderedFields => orderedFields;
    private IEnumerable<ReadDocumentExtractedFieldDto> FieldListRoots => OrderedFields.Where(f => IsFieldVisible(f) && !HasVisibleParent(f));
    //private IEnumerable<ReadDocumentExtractedFieldDto> LineItemRoots => OrderedFields.Where(f =>
    //    IsLineItemField(f) && parents.GetValueOrDefault(f.Id) is null);
    // Also include direct flat roots that carry Children when a row parent is absent.
    private IEnumerable<ReadDocumentExtractedFieldDto> HierarchicalLineItemRoots => OrderedFields.Where(f =>
        IsLineItemField(f) && (parents.GetValueOrDefault(f.Id) is null || f.Children.Count > 0));
    // Layout tables are never invoice line items.
    private bool IsGenericLayoutTable(ReadDocumentExtractedFieldDto field) => field.IsTable && !IsLineItemField(field);
    private IEnumerable<ReadDocumentExtractedFieldDto> TableRoots => OrderedFields
        .Where(f => f.IsTable || f.IsTableRow || f.IsTableCell || GetTableIndex(f) is not null)
        .Where(f => f.IsTableRow || f.IsTableCell || f.IsTable)
        .GroupBy(GetTableIndex)
        .Where(g => g.Key is not null)
        .Select(g => g.First());
    private IEnumerable<ReadDocumentExtractedFieldDto> Children(ReadDocumentExtractedFieldDto field) =>
        field.Children.Count > 0
            ? field.Children.AsEnumerable()
            : OrderedFields.Where(f => parents.GetValueOrDefault(f.Id) == field.Id);
    private IEnumerable<ReadDocumentExtractedFieldDto> TableRows(ReadDocumentExtractedFieldDto table)
    {
        var tableIndex = GetTableIndex(table);
        if (tableIndex is null) return [];

        var hierarchicalRows = Children(table).Where(f => f.IsTableRow).ToArray();
        if (hierarchicalRows.Length > 0)
            return hierarchicalRows.OrderBy(f => f.TableRowIndex ?? int.MaxValue).ThenBy(f => f.SortOrder);

        return OrderedFields
            .Where(f => f.IsTable || f.IsTableCell || f.IsTableRow)
            .Where(f => GetTableIndex(f) == tableIndex)
            .Select(GetTableRowIndex)
            .Where(index => index is not null)
            .Distinct()
            .OrderBy(index => index)
            .Select(index => new ReadDocumentExtractedFieldDto
            {
                FieldKey = $"Table{tableIndex.Value + 1}R{index.Value + 1}",
                IsTableRow = true,
                TableIndex = tableIndex,
                TableRowIndex = index
            });
    }
    private IEnumerable<ReadDocumentExtractedFieldDto> TableCells(ReadDocumentExtractedFieldDto row)
    {
        var tableIndex = row.TableIndex;
        var rowIndex = row.TableRowIndex;
        if (tableIndex is null || rowIndex is null) return [];

        var hierarchicalCells = row.Children.Where(f => f.IsTableCell).ToArray();
        if (hierarchicalCells.Length > 0)
            return hierarchicalCells.OrderBy(GetTableColumnIndex).ThenBy(f => f.SortOrder);

        return OrderedFields
            .Where(f => f.IsTableCell || f.IsTable)
            .Where(f => GetTableIndex(f) == tableIndex && GetTableRowIndex(f) == rowIndex)
            .OrderBy(GetTableColumnIndex)
            .ThenBy(f => f.SortOrder);
    }
    private static int? GetTableIndex(ReadDocumentExtractedFieldDto? field)
    {
        if (field is null) return null;
        if (field.TableIndex is { } tableIndex) return tableIndex;

        var match = System.Text.RegularExpressions.Regex.Match(
            $"{field.FieldKey} {field.Path}",
            @"(?:Table|Tables\[)(?<index>\d+)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (!match.Success) return null;
        return int.TryParse(match.Groups["index"].Value, out var oneBasedIndex)
            ? oneBasedIndex - (field.FieldKey.StartsWith("Table", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            : null;
    }
    private static int? GetTableRowIndex(ReadDocumentExtractedFieldDto? field)
    {
        if (field is null) return null;
        if (field.TableRowIndex is { } rowIndex) return rowIndex;
        var match = System.Text.RegularExpressions.Regex.Match(
            $"{field.FieldKey} {field.Path}",
            @"(?:R|Rows\[)(?<index>\d+)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return match.Success && int.TryParse(match.Groups["index"].Value, out var row)
            ? row - (field.FieldKey.Contains('R', StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            : null;
    }
    private static int? GetTableColumnIndex(ReadDocumentExtractedFieldDto? field)
    {
        if (field is null) return null;
        var match = System.Text.RegularExpressions.Regex.Match(
            $"{field.FieldKey} {field.Path}",
            @"(?:C|Cells\[)(?<index>\d+)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (match.Success && int.TryParse(match.Groups["index"].Value, out var column))
            return column - (field.FieldKey.Contains('C', StringComparison.OrdinalIgnoreCase) ? 1 : 0);
        return field.TableColumnIndex;
    }
    private static bool IsLayoutTableContainer(ReadDocumentExtractedFieldDto field) =>
        field.IsTable && GetTableRowIndex(field) is null;

    private bool IsLineItemField(ReadDocumentExtractedFieldDto field) =>
        field.IsLineItem
        || (field.Group ?? Definition(field)?.Group) == DocumentFieldGroup.Items
        || IsItemsIndexPath(field.Path)
        || IsItemsIndexFieldKey(field.FieldKey);
    private static bool IsItemsIndexPath(string? path) => !string.IsNullOrWhiteSpace(path) &&
        (System.Text.RegularExpressions.Regex.IsMatch(path, @"(?:^|\.)Items(?:\[\d+\]|\[\*\])(?:\.|$)", System.Text.RegularExpressions.RegexOptions.IgnoreCase)
         || System.Text.RegularExpressions.Regex.IsMatch(path, @"(?:^|\.)Items(?:\[\d+\]|\[\*\])$", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
    private static bool IsItemsIndexFieldKey(string fieldKey) =>
        !string.IsNullOrWhiteSpace(fieldKey) &&
        System.Text.RegularExpressions.Regex.IsMatch(fieldKey, @"^Items(?:\[\d+\]|\[\*\])$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    private string TableCellLabel(ReadDocumentExtractedFieldDto cell) => LanguageService.T(FieldLabel(cell));
    private static string TableCellValue(ReadDocumentExtractedFieldDto cell) => cell.NormalizedValue ?? cell.Value;

    private static string LayoutTableRowStableLabel(ReadDocumentExtractedFieldDto row) => row.TableRowIndex is { } index ? $"Row {index + 1}" : row.FieldKey;
    private static string LayoutTableIndexLabel(ReadDocumentExtractedFieldDto table) => table.TableIndex is { } index ? $"Table {index + 1}" : table.FieldKey;

    private async Task OnPrimaryRunChanged(string? value)
    {
        if (!CanReview || busy || loading || runSelectionLoading)
            return;

        if (string.IsNullOrWhiteSpace(value) || value == selectedPrimaryRunKey)
            return;

        var previousPrimary = selectedPrimaryRunKey;
        selectedPrimaryRunKey = value;

        if (!await EnsureRunLoadedAsync(selectedPrimaryRunKey))
        {
            selectedPrimaryRunKey = previousPrimary;
            return;
        }

        if (selectedComparedRunKey == selectedPrimaryRunKey)
        {
            var fallback = runOptions.FirstOrDefault(option => option.Key != selectedPrimaryRunKey)?.Key;
            selectedComparedRunKey = fallback ?? selectedComparedRunKey;
        }

        if (!await EnsureRunLoadedAsync(selectedComparedRunKey))
            selectedComparedRunKey = previousPrimary;

        BuildRunDiff();
        await InvokeAsync(StateHasChanged);
    }

    private async Task OnComparedRunChanged(string? value)
    {
        if (!CanReview || busy || loading || runSelectionLoading)
            return;

        if (string.IsNullOrWhiteSpace(value) || value == selectedComparedRunKey)
            return;

        if (value == selectedPrimaryRunKey)
            return;

        var previousCompared = selectedComparedRunKey;
        selectedComparedRunKey = value;

        if (!await EnsureRunLoadedAsync(selectedComparedRunKey))
        {
            selectedComparedRunKey = previousCompared;
            return;
        }

        BuildRunDiff();
        await InvokeAsync(StateHasChanged);
    }

    private async Task<bool> LoadRunSelectionsAsync(Guid requestedId, ReadDocumentExtractionDto? currentExtraction)
    {
        runSelectionLoading = true;
        runSelectionError = null;
        try
        {
            acceptedExtraction = await TryLoadAcceptedExtractionAsync(requestedId);
            historicalRuns = await LoadHistoricalExtractionsAsync(requestedId, currentExtraction);
            BuildRunOptions(currentExtraction);
            await EnsureRunSelectionsAsync();
            BuildRunDiff();
            return true;
        }
        catch (Exception) when (!disposed)
        {
            runSelectionError = LanguageService.T("Documents.Review.RequestFailed");
            runOptions = [];
            runDiffs = [];
            comparedExtraction = null;
            return false;
        }
        finally
        {
            runSelectionLoading = false;
        }
    }

    private async Task<ReadDocumentExtractionDto?> TryLoadAcceptedExtractionAsync(Guid documentId)
    {
        try
        {
            var accepted = await SendAsync<ReadDocumentExtractionDto>($"api/Documents/{documentId}/extraction", HttpMethod.Get,
                query: new Dictionary<string, string?> { ["target"] = DocumentExtractionReadTarget.Accepted.ToString() });
            return accepted;
        }
        catch (ReviewRequestException ex) when (ex.Error.Status is (int)HttpStatusCode.NotFound or (int)HttpStatusCode.NoContent)
        {
            return null;
        }
    }

    private async Task<IReadOnlyList<ReadDocumentExtractionDto>> LoadHistoricalExtractionsAsync(Guid documentId, ReadDocumentExtractionDto? currentExtraction)
    {
        var runs = new List<ReadDocumentExtractionDto>();
        var lookup = new HashSet<Guid>();

        if (currentExtraction is not null)
        {
            runs.Add(currentExtraction);
            lookup.Add(currentExtraction.Id);
        }

        if (acceptedExtraction is not null && lookup.Add(acceptedExtraction.Id))
            runs.Add(acceptedExtraction);

        var pointer = currentExtraction?.PreviousExtractionId;
        while (pointer is { } extractionId && extractionId != Guid.Empty && lookup.Add(extractionId))
        {
            try
            {
                var previous = await SendAsync<ReadDocumentExtractionDto>($"api/Documents/{documentId}/extraction", HttpMethod.Get,
                    query: new Dictionary<string, string?> { ["extractionId"] = extractionId.ToString() });
                if (previous is null)
                    break;

                runs.Add(previous);
                pointer = previous.PreviousExtractionId;
            }
            catch (ReviewRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.NotFound)
            {
                break;
            }
        }

        return [.. runs.OrderByDescending(run => run.RunNumber).ThenByDescending(run => run.ExtractedAt)];
    }

    private void BuildRunOptions(ReadDocumentExtractionDto? currentExtraction)
    {
        var options = new List<ReviewRunOption>();

        if (currentExtraction is not null)
            options.Add(ToRunOption(currentExtraction, "current", ReviewRunSelectionKind.Current, isReadOnly: false));

        if (acceptedExtraction is not null)
            options.Add(ToRunOption(acceptedExtraction, "accepted", ReviewRunSelectionKind.Accepted, isReadOnly: true));

        foreach (var historical in historicalRuns)
        {
            if (currentExtraction is not null && historical.Id == currentExtraction.Id)
                continue;
            if (acceptedExtraction is not null && historical.Id == acceptedExtraction.Id)
                continue;

            options.Add(ToRunOption(historical, $"run:{historical.Id}", ReviewRunSelectionKind.Historical, isReadOnly: true));
        }

        runOptions = options;
    }

    private static ReviewRunOption ToRunOption(ReadDocumentExtractionDto run, string key, ReviewRunSelectionKind kind, bool isReadOnly) => new()
    {
        Key = key,
        Kind = kind,
        ExtractionId = run.Id,
        RunNumber = run.RunNumber,
        IsCurrent = run.IsCurrent,
        IsAccepted = run.IsAccepted,
        SourceContentVersion = run.SourceContentVersion,
        ExtractedAtUtc = run.ExtractedAt,
        Provider = run.Provider,
        IsReadOnly = isReadOnly,
        UnknownProvenance = string.IsNullOrWhiteSpace(run.Provider)
            || string.IsNullOrWhiteSpace(run.SourceContentVersion)
            || string.Equals(run.SourceContentVersion, "unknown", StringComparison.OrdinalIgnoreCase)
    };

    private async Task EnsureRunSelectionsAsync()
    {
        if (!runOptions.Any())
        {
            selectedPrimaryRunKey = "current";
            selectedComparedRunKey = "accepted";
            comparedExtraction = null;
            return;
        }

        if (!runOptions.Any(option => option.Key == selectedPrimaryRunKey))
            selectedPrimaryRunKey = runOptions.First().Key;

        if (!runOptions.Any(option => option.Key == selectedComparedRunKey) || selectedComparedRunKey == selectedPrimaryRunKey)
            selectedComparedRunKey = runOptions.FirstOrDefault(option => option.Key != selectedPrimaryRunKey)?.Key ?? selectedPrimaryRunKey;

        await EnsureRunLoadedAsync(selectedPrimaryRunKey);
        await EnsureRunLoadedAsync(selectedComparedRunKey);
        comparedExtraction = ResolveRunExtraction(selectedComparedRunKey);
    }

    private async Task<bool> EnsureRunLoadedAsync(string runKey)
    {
        if (string.IsNullOrWhiteSpace(runKey))
            return false;

        if (runKey == "current")
            return extraction is not null;

        if (runKey == "accepted")
            return acceptedExtraction is not null;

        if (!runKey.StartsWith("run:", StringComparison.OrdinalIgnoreCase))
            return false;

        if (!Guid.TryParse(runKey[4..], out var extractionId))
            return false;

        if (historicalRuns.Any(run => run.Id == extractionId))
            return true;

        try
        {
            var loaded = await SendAsync<ReadDocumentExtractionDto>($"api/Documents/{DocumentId}/extraction", HttpMethod.Get,
                query: new Dictionary<string, string?> { ["extractionId"] = extractionId.ToString() });
            if (loaded is null)
                return false;

            historicalRuns = [loaded, .. historicalRuns.Where(run => run.Id != loaded.Id)];
            BuildRunOptions(extraction);
            return true;
        }
        catch (ReviewRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    private ReadDocumentExtractionDto? ResolveRunExtraction(string runKey)
    {
        if (string.Equals(runKey, "current", StringComparison.OrdinalIgnoreCase))
            return extraction;

        if (string.Equals(runKey, "accepted", StringComparison.OrdinalIgnoreCase))
            return acceptedExtraction;

        if (runKey.StartsWith("run:", StringComparison.OrdinalIgnoreCase)
            && Guid.TryParse(runKey[4..], out var extractionId))
            return historicalRuns.FirstOrDefault(run => run.Id == extractionId);

        return null;
    }

    private void BuildRunDiff()
    {
        var primary = SelectedPrimaryRunExtraction;
        var compared = SelectedComparedRunExtraction;
        comparedExtraction = compared;

        if (primary is null || compared is null || primary.Id == compared.Id)
        {
            runDiffs = [];
            return;
        }

        var primaryFields = BuildRunFieldMap(primary);
        var comparedFields = BuildRunFieldMap(compared);

        var diffs = new List<ReviewRunFieldDiff>();

        foreach (var comparedEntry in comparedFields)
        {
            if (!primaryFields.TryGetValue(comparedEntry.Key, out var primaryField))
            {
                diffs.Add(new ReviewRunFieldDiff
                {
                    FieldKey = comparedEntry.Key,
                    LabelKey = comparedEntry.Value.LabelKey,
                    Kind = ReviewRunFieldDiffKind.Added,
                    ComparedValue = comparedEntry.Value.Value,
                    ComparedNormalizedValue = comparedEntry.Value.NormalizedValue,
                    BaseSourceContentVersion = primary.SourceContentVersion,
                    ComparedSourceContentVersion = compared.SourceContentVersion
                });
                continue;
            }

            if (string.Equals(primaryField.Value, comparedEntry.Value.Value, StringComparison.Ordinal)
                && string.Equals(primaryField.NormalizedValue, comparedEntry.Value.NormalizedValue, StringComparison.Ordinal))
                continue;

            diffs.Add(new ReviewRunFieldDiff
            {
                FieldKey = comparedEntry.Key,
                LabelKey = comparedEntry.Value.LabelKey,
                Kind = ReviewRunFieldDiffKind.Changed,
                BaseValue = primaryField.Value,
                BaseNormalizedValue = primaryField.NormalizedValue,
                ComparedValue = comparedEntry.Value.Value,
                ComparedNormalizedValue = comparedEntry.Value.NormalizedValue,
                BaseSourceContentVersion = primary.SourceContentVersion,
                ComparedSourceContentVersion = compared.SourceContentVersion
            });
        }

        foreach (var primaryEntry in primaryFields)
        {
            if (comparedFields.ContainsKey(primaryEntry.Key))
                continue;

            diffs.Add(new ReviewRunFieldDiff
            {
                FieldKey = primaryEntry.Key,
                LabelKey = primaryEntry.Value.LabelKey,
                Kind = ReviewRunFieldDiffKind.Missing,
                BaseValue = primaryEntry.Value.Value,
                BaseNormalizedValue = primaryEntry.Value.NormalizedValue,
                BaseSourceContentVersion = primary.SourceContentVersion,
                ComparedSourceContentVersion = compared.SourceContentVersion
            });
        }

        runDiffs = [.. diffs
            .OrderBy(diff => diff.Kind)
            .ThenBy(diff => diff.FieldKey, StringComparer.OrdinalIgnoreCase)];
    }

    private static Dictionary<string, (string LabelKey, string? Value, string? NormalizedValue)> BuildRunFieldMap(ReadDocumentExtractionDto run)
    {
        var map = new Dictionary<string, (string LabelKey, string? Value, string? NormalizedValue)>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in FlattenFields(run.Fields))
        {
            var key = BuildFieldIdentity(field);
            map[key] = (field.LabelKey ?? field.FieldKey, field.Value, field.NormalizedValue);
        }

        return map;
    }

    private static IEnumerable<ReadDocumentExtractedFieldDto> FlattenFields(IEnumerable<ReadDocumentExtractedFieldDto> fields)
    {
        foreach (var field in fields)
        {
            yield return field;
            foreach (var child in FlattenFields(field.Children))
                yield return child;
        }
    }

    private static string BuildFieldIdentity(ReadDocumentExtractedFieldDto field)
    {
        if (!string.IsNullOrWhiteSpace(field.Path))
            return field.Path.Trim();

        if (!string.IsNullOrWhiteSpace(field.FieldKey))
            return field.FieldKey.Trim();

        return field.Id.ToString();
    }

    private static string RunOptionText(ReviewRunOption option) => option.Kind switch
    {
        ReviewRunSelectionKind.Current => $"current:{option.RunNumber}",
        ReviewRunSelectionKind.Accepted => $"accepted:{option.RunNumber}",
        _ => $"run:{option.RunNumber}"
    };

    private string RunOptionLabel(ReviewRunOption option)
    {
        var prefixKey = option.Kind switch
        {
            ReviewRunSelectionKind.Current => "Documents.Review.Runs.Current",
            ReviewRunSelectionKind.Accepted => "Documents.Review.Runs.Accepted",
            _ => "Documents.Review.Runs.Historical"
        };
        var prefix = LanguageService.T(prefixKey);
        var runText = option.RunNumber is { } runNumber ? $"# {runNumber}" : LanguageService.T("Documents.Workspace.CapabilityUnavailable");
        var source = SourceContentVersionText(option.SourceContentVersion);
        return $"{prefix} · {runText} · {source}";
    }

    private string RunDiffTypeText(ReviewRunFieldDiffKind kind) => kind switch
    {
        ReviewRunFieldDiffKind.Added => LanguageService.T("Documents.Review.Comparison.Added"),
        ReviewRunFieldDiffKind.Changed => LanguageService.T("Documents.Review.Comparison.Changed"),
        ReviewRunFieldDiffKind.Missing => LanguageService.T("Documents.Review.Comparison.Missing"),
        _ => kind.ToString()
    };

    private static Color RunDiffColor(ReviewRunFieldDiffKind kind) => kind switch
    {
        ReviewRunFieldDiffKind.Added => Color.Success,
        ReviewRunFieldDiffKind.Changed => Color.Warning,
        ReviewRunFieldDiffKind.Missing => Color.Error,
        _ => Color.Default
    };

    private string RunDiffFieldLabel(ReviewRunFieldDiff diff)
    {
        var translated = LanguageService.T(diff.LabelKey);
        return string.Equals(translated, diff.LabelKey, StringComparison.Ordinal) ? diff.FieldKey : translated;
    }

    private static string RunDiffValueText(string? value, string? normalized)
    {
        if (!string.IsNullOrWhiteSpace(normalized))
            return normalized;

        return string.IsNullOrWhiteSpace(value) ? "-" : value;
    }


    private IEnumerable<ReadDocumentExtractedFieldDto> FieldListChildren(ReadDocumentExtractedFieldDto field) =>
        OrderedFields.Where(f => IsFieldVisible(f) && parents.GetValueOrDefault(f.Id) == field.Id);
    private IReadOnlyList<ReviewShortcut> Shortcuts =>
    [
        new() { Key = "a", TitleKey = "Documents.Extraction.Approve", Callback = ApproveAsync, Enabled = () => CanApprove },
        new() { Key = "r", TitleKey = "Documents.Extraction.Reject", Callback = OpenRejectAsync, Enabled = () => !Locked && !busy },
        new() { Key = "c", TitleKey = "Documents.Review.ConfirmField", Callback = ConfirmFieldAsync, Enabled = () => !Locked && !busy && SelectedField is not null },
        new() { Key = "j", TitleKey = "Documents.Review.Next", Callback = () => NavigateAsync(ReviewNavigationDirection.Next), Enabled = () => !busy && neighbours?.NextDocumentId is not null },
        new() { Key = "k", TitleKey = "Documents.Review.Previous", Callback = () => NavigateAsync(ReviewNavigationDirection.Previous), Enabled = () => !busy && neighbours?.PreviousDocumentId is not null }
    ];

    private string? normalizedReturnUrl;
    private bool showHeaderToolsPanel;

    private void ToggleHeaderToolsPanel() => showHeaderToolsPanel = !showHeaderToolsPanel;

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        await RefreshReviewAuthorizationAsync();
        await base.OnInitializedAsync();
    }

    private async Task RefreshReviewAuthorizationAsync()
    {
        var version = CurrentUser.AuthorizationVersion;
        CanReview = false;
        var allowed = CurrentUser.IsAuthenticated &&
            (await CurrentUser.IsInRole("admin", lifetime.Token) || await CurrentUser.HasPermission("DocumentReview", lifetime.Token));
        if (!disposed && version == CurrentUser.AuthorizationVersion)
            CanReview = allowed;
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        LanguageService.OnChange += RefreshLanguage;
        CurrentUser.OnChange += UserChanged;
        ApiErrors.ExceptionCaptured += CaptureApiErrorAsync;
    }

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (!CanReview || disposed) return;
        normalizedReturnUrl = NormalizeReturnUrl(ReturnUrl);
        var route = Navigation.ToBaseRelativePath(Navigation.Uri).Split('?')[0].Split('#')[0].TrimEnd('/');
        if (route.Equals("crm/documents/review", StringComparison.OrdinalIgnoreCase)) DocumentId = Guid.Empty;
        var parsed = Enum.TryParse<DocumentReviewFacet>(Facet, true, out var value) && Enum.IsDefined(value) ? value : DocumentReviewFacet.Pending;
        if (!initialized || parsed != activeFacet)
        {
            if (parsed != activeFacet) loadedDocumentId = Guid.Empty;
            activeFacet = parsed;
            await LoadQueueAsync();
        }
        if (!initialized)
        {
            await LoadSettingAsync();
            initialized = true;
        }
        if (DocumentId == Guid.Empty)
        {
            ClearDocumentState();
            if (queue.FirstOrDefault() is { } first) NavigateToDocument(first.DocumentId);
            return;
        }
        if (loadedDocumentId != DocumentId)
        {
            ClearDocumentState();
            await LoadDocumentAsync();
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (disposed || !CanReview) return;
        if (shortcutModule is null)
        {
            try
            {
                shortcutModule = await JS.InvokeAsync<IJSObjectReference>("import", "./js/document-review.js");
                shortcutReference = DotNetObjectReference.Create(this);
                if (shortcutModule is not null) await shortcutModule.InvokeVoidAsync("attach", shortcutReference);
            }
            catch (JSDisconnectedException) { }
        }
        if (!hubInitialized) await ConnectHubAsync();
        if (hub is not null && subscribedJobId != JobId)
        {
            try
            {
                if (subscribedJobId is { } old) await hub.UnsubscribeAsync(old, null!, lifetime.Token);
                if (JobId is { } job) await hub.SubscribeAsync(job, null!, lifetime.Token);
                subscribedJobId = JobId;
            }
            catch (Exception) when (!disposed) { errorMessage = LanguageService.T("Documents.Review.LiveUpdatesUnavailable"); }
        }

        if (pendingSelectedFieldScroll && shortcutModule is not null && !string.IsNullOrWhiteSpace(selectedFieldKey))
        {
            try { await shortcutModule.InvokeVoidAsync("scrollFieldIntoView", selectedFieldKey, pendingSelectedFieldAncestorKeys); }
            catch (JSDisconnectedException) { }
            pendingSelectedFieldScroll = false;
            pendingSelectedFieldAncestorKeys = [];
        }
    }

    private void RefreshLanguage() => _ = InvokeAsync(() =>
    {
        if (extraction is not null)
            highlights = [.. DocumentReviewMapping.Highlights(extraction, LowConfidenceThreshold).Select(h => h with { Tooltip = h.Tooltip is null ? null : LanguageService.T(h.Tooltip) })];
        StateHasChanged();
    });

    private async Task LoadSegmentsAsync(Guid documentId, ReadDocumentExtractionDto? currentExtraction)
    {
        segmentLoading = true;
        segmentError = null;
        try
        {
            var result = await SendAsync<ReadDocumentSegmentsResultDto>($"api/DocumentSegments/document/{documentId}", HttpMethod.Get);
            segmentResult = result;
            segments = [.. (result?.Segments ?? []).OrderBy(s => s.SegmentNumber)];

            if (!segments.Any())
            {
                selectedSegmentId = null;
                segmentHistory = [];
                segmentDraftStartPage = null;
                segmentDraftEndPage = null;
                segmentDraftComment = null;
                return;
            }

            selectedSegmentId = currentExtraction?.SegmentId is { } extractionSegmentId && segments.Any(s => s.Id == extractionSegmentId)
                ? extractionSegmentId
                : segments.First().Id;

            var selected = SelectedSegment;
            segmentDraftStartPage = selected?.CurrentBoundary?.StartPage;
            segmentDraftEndPage = selected?.CurrentBoundary?.EndPage;
            segmentDraftComment = null;
            segmentHistory = selectedSegmentId is { } id ? await LoadSegmentHistoryAsync(id) : [];
        }
        catch (ReviewRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.NotFound)
        {
            segmentResult = null;
            segments = [];
            selectedSegmentId = null;
            segmentHistory = [];
        }
        catch (ReviewRequestException ex)
        {
            segmentError = ErrorText(ex.Error);
            segmentResult = null;
            segments = [];
            selectedSegmentId = null;
            segmentHistory = [];
        }
        catch (Exception) when (!disposed)
        {
            segmentError = LanguageService.T("Documents.Review.RequestFailed");
            segmentResult = null;
            segments = [];
            selectedSegmentId = null;
            segmentHistory = [];
        }
        finally
        {
            segmentLoading = false;
        }
    }

    private async Task<IReadOnlyList<ReadDocumentSegmentReviewEventDto>> LoadSegmentHistoryAsync(Guid segmentId)
    {
        try
        {
            return await SendAsync<List<ReadDocumentSegmentReviewEventDto>>($"api/DocumentSegments/{segmentId}/history", HttpMethod.Get) ?? [];
        }
        catch (ReviewRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.NotFound)
        {
            return [];
        }
        catch (ReviewRequestException ex)
        {
            segmentError = ErrorText(ex.Error);
            return [];
        }
        catch (Exception) when (!disposed)
        {
            segmentError = LanguageService.T("Documents.Review.RequestFailed");
            return [];
        }
    }

    private async Task<ReadDocumentExtractionDto?> TryLoadSegmentExtractionAsync(Guid documentId, Guid segmentId)
    {
        try
        {
            return await SendAsync<ReadDocumentExtractionDto>($"api/Documents/{documentId}/extraction", HttpMethod.Get,
                query: new Dictionary<string, string?> { ["segmentId"] = segmentId.ToString() });
        }
        catch (ReviewRequestException ex) when (ex.Error.Status is (int)HttpStatusCode.NotFound or (int)HttpStatusCode.NoContent)
        {
            return null;
        }
    }

    private static bool IsBoundaryRangeValid(int? startPage, int? endPage) =>
        startPage is > 0 && endPage is > 0 && startPage <= endPage;

    private string SegmentStatusText(DocumentSegmentStatus status) => LanguageService.T($"Documents.Review.Segment.Status.{status}");

    private string SegmentOverlapText(DocumentSegmentOverlapState state) => LanguageService.T($"Documents.Review.Segment.Overlap.{state}");

    private static string SegmentBoundaryRange(ReadDocumentSegmentBoundaryDto? boundary) =>
        boundary is null ? "-" : $"{boundary.StartPage}-{boundary.EndPage}";

    private bool CanSaveSegmentBoundary => CanReview
        && !busy
        && !loading
        && !segmentBusy
        && SelectedSegment is not null
        && IsBoundaryRangeValid(segmentDraftStartPage, segmentDraftEndPage);

    private async Task SaveSegmentBoundaryAsync()
    {
        if (!CanSaveSegmentBoundary || SelectedSegment is null)
            return;

        segmentBusy = true;
        segmentError = null;
        try
        {
            var request = new ReviewDocumentSegmentBoundaryDto
            {
                StartPage = segmentDraftStartPage!.Value,
                EndPage = segmentDraftEndPage!.Value,
                Comment = segmentDraftComment,
                RowVersion = SelectedSegment.RowVersion
            };

            await SendAsync<object>($"api/DocumentSegments/{SelectedSegment.Id}/boundary", HttpMethod.Put, request);

            await LoadSegmentsAsync(DocumentId, extraction);
            if (selectedSegmentId is { } selected)
                await SelectSegmentAsync(selected);
        }
        catch (ReviewRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.Conflict)
        {
            segmentError = LanguageService.T("Documents.Review.Conflict.ReloadPrompt");
            var latest = await SendAsync<ReadDocumentSegmentDto>($"api/DocumentSegments/{SelectedSegment.Id}", HttpMethod.Get);
            if (latest is not null)
            {
                segments = [.. segments.Select(s => s.Id == latest.Id ? latest : s)];
                segmentDraftStartPage = latest.CurrentBoundary?.StartPage;
                segmentDraftEndPage = latest.CurrentBoundary?.EndPage;
            }
            segmentHistory = await LoadSegmentHistoryAsync(SelectedSegment.Id);
        }
        catch (ReviewRequestException ex)
        {
            segmentError = ErrorText(ex.Error);
        }
        catch (Exception) when (!disposed)
        {
            segmentError = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            segmentBusy = false;
            if (!disposed) await InvokeAsync(StateHasChanged);
        }
    }

    private void ResetSegmentBoundaryDraft()
    {
        var segment = SelectedSegment;
        segmentDraftStartPage = segment?.CurrentBoundary?.StartPage;
        segmentDraftEndPage = segment?.CurrentBoundary?.EndPage;
        segmentDraftComment = null;
    }

    private void SetSegmentBoundaryStart(int? value)
    {
        segmentDraftStartPage = value;
        segmentError = null;
    }

    private void SetSegmentBoundaryEnd(int? value)
    {
        segmentDraftEndPage = value;
        segmentError = null;
    }

    private void SetSegmentBoundaryComment(string? value)
    {
        segmentDraftComment = value;
    }

    private void SetSegmentError(string errorKey)
    {
        segmentError = LanguageService.T(errorKey);
    }

    private void ApplyExtractionState(ReadDocumentExtractionDto? value, Guid requestedId)
    {
        extraction = value;
        categoryId = value?.CategoryId;
        originalCategoryId = categoryId;
        originalSuggestedCategoryName = value?.SuggestedCategoryName;
        originalValues = value?.Fields.ToDictionary(f => f.Id, f => (f.Value, f.NormalizedValue)) ?? [];
        dirty = false;
        loadedDocumentId = requestedId;

        if (value is not null)
        {
            fieldDefinitions = value.Fields.ToDictionary(f => f.Id, f => DocumentReviewMapping.Definition(value, f));
            orderedFields = [.. value.Fields.OrderBy(f => f.SortOrder).ThenBy(f => fieldDefinitions.GetValueOrDefault(f.Id)?.SortOrder ?? 0)];
            parents = DocumentReviewMapping.Parents(value);
            overlays = DocumentReviewMapping.Overlays(value, LowConfidenceThreshold);
            highlights = [.. DocumentReviewMapping.Highlights(value, LowConfidenceThreshold).Select(h => h with { Tooltip = h.Tooltip is null ? null : LanguageService.T(h.Tooltip) })];

            if (!string.IsNullOrWhiteSpace(selectedFieldKey) && value.Fields.All(f => DocumentReviewMapping.Key(f) != selectedFieldKey))
                selectedFieldKey = null;
        }
        else
        {
            overlays = [];
            highlights = [];
            parents = new Dictionary<Guid, Guid?>();
            fieldDefinitions = new Dictionary<Guid, ReadDocumentFieldDefinitionDto?>();
            orderedFields = [];
            selectedFieldKey = null;
        }
    }
    private void ClearDocumentState()
    {
        documentLoadGeneration++;
        extraction = null; history = []; partyMatches = null; partyMatchesError = null; partyMatchesLoading = false; overlays = []; highlights = [];
        acceptedExtraction = null; comparedExtraction = null; historicalRuns = []; runOptions = []; runDiffs = [];
        runSelectionLoading = false; runSelectionError = null; selectedPrimaryRunKey = "current"; selectedComparedRunKey = "accepted";
        segmentResult = null; segments = []; selectedSegmentId = null; segmentHistory = [];
        segmentLoading = false; segmentBusy = false; segmentError = null;
        segmentDraftStartPage = null; segmentDraftEndPage = null; segmentDraftComment = null;
        invoiceCandidates = []; invoiceCandidatesLoading = false; invoiceCandidatesError = null; invoiceCandidatesErrorStatus = null;
        documentRelationships = []; documentRelatedRecords = []; relationshipsLoading = false; relatedRecordsLoading = false;
        relationshipsError = null; relatedRecordsError = null;
        relationshipReviewComment = null; relatedRecordReviewComment = null; story150ReviewBusy = false;
        selectedInvoiceCandidateId = null; isSubmitting = false; conflictReason = null; validationReasonCodes = [];
        lastSavedCandidate = null; invoiceCandidateEdit.CandidateId = Guid.Empty; invoiceCandidateEdit.RowVersion = Guid.Empty;
        invoiceCandidateEdit.Kind = null; invoiceCandidateEdit.Lines = null; invoiceCandidateEdit.TaxBreakdowns = null; invoiceCandidateEdit.Data = [];

        parents = new Dictionary<Guid, Guid?>();
        fieldDefinitions = new Dictionary<Guid, ReadDocumentFieldDefinitionDto?>();
        orderedFields = [];
        neighbours = null; categoryId = null; selectedFieldKey = null; lineItemsTree = null; pendingSelectedFieldScroll = false;
        pendingSelectedFieldAncestorKeys = [];
        originalValues = []; originalCategoryId = null; originalSuggestedCategoryName = null;
        loadedDocumentId = Guid.Empty; loading = false; dirty = false;
    }
    private void UserChanged() => _ = InvokeAsync(async () =>
    {
        if (disposed) return;
        await RefreshReviewAuthorizationAsync();
        if (disposed) return;
        if (!CanReview)
        {
            ClearDocumentState();
            queue = []; initialized = false;
            StateHasChanged();
            foreach (var handler in hubHandlers) handler.Dispose();
            hubHandlers.Clear();
            if (hub is not null && subscribedJobId is { } job)
            {
                try { await hub.UnsubscribeAsync(job, null!, lifetime.Token); }
                catch (Exception) when (!disposed) { }
            }
            hub = null; subscribedJobId = null; hubInitialized = false;
            if (shortcutModule is not null)
            {
                try { await shortcutModule.InvokeVoidAsync("dispose"); await shortcutModule.DisposeAsync(); }
                catch (JSDisconnectedException) { }
                shortcutModule = null;
                shortcutReference?.Dispose();
                shortcutReference = null;
            }
        }
        else await OnParametersSetAsync();
        StateHasChanged();
    });

    private async Task LoadQueueAsync(bool append = false)
    {
        if (!CanReview || disposed) return;
        var requestedFacet = activeFacet;
        var requestedPage = append ? page + 1 : 1;
        try
        {
            var response = await LoadQueueResponseAsync(activeFacet, requestedPage);
            if (!CanReview || disposed || requestedFacet != activeFacet) return;
            queue = append ? [.. queue.Concat(response?.Items.Items ?? []).DistinctBy(d => d.DocumentId)] : response?.Items.Items ?? [];
            queueTotal = response?.Items.Total ?? 0;
            totalPages = response?.Items.TotalPages ?? 0;
            page = requestedPage;
            facets = [.. Enum.GetValues<DocumentReviewFacet>().Select(f => new ReviewQueueFacet
            {
                Key = f,
                TitleKey = $"Documents.Review.Facet.{f}",
                Count = response?.FacetCounts.FirstOrDefault(c => c.Key.Equals(f.ToString(), StringComparison.OrdinalIgnoreCase)).Value ?? 0,
                Color = FacetColor(f)
            })];
            if (response is not null) ReviewQueue.Update(response.FacetCounts);
        }
        catch (ReviewRequestException ex) { errorMessage = ErrorText(ex.Error); }
    }

    private static Color? FacetColor(DocumentReviewFacet facet) => facet switch
    {
        DocumentReviewFacet.Pending => Color.Warning,
        DocumentReviewFacet.NewCategory => Color.Info,
        DocumentReviewFacet.LowConfidence => Color.Secondary,
        DocumentReviewFacet.Failed => Color.Error,
        DocumentReviewFacet.Approved => Color.Success,
        DocumentReviewFacet.Rejected => Color.Error,
        _ => null
    };

    private async Task<DocumentReviewQueueResponse?> LoadQueueResponseAsync(DocumentReviewFacet facet, int requestedPage)
    {
        var endpoint = $"api/Documents/review/queue?facet={facet}&page={requestedPage}&pageSize=20";
        return await SendAsync<DocumentReviewQueueResponse>(endpoint, HttpMethod.Get)
            ?? new DocumentReviewQueueResponse { FacetCounts = new(StringComparer.OrdinalIgnoreCase) };
    }

    private async Task LoadMoreAsync()
    {
        if (busy || loading || page >= totalPages) return;
        busy = true;
        StateHasChanged();
        try { await LoadQueueAsync(true); }
        finally { busy = false; if (!disposed) StateHasChanged(); }
    }

    private async Task LoadDocumentAsync()
    {
        if (!CanReview || disposed) return;
        var requestedId = DocumentId;
        if (requestedId == Guid.Empty) { ClearDocumentState(); return; }
        var generation = ++documentLoadGeneration;
        loading = true; errorMessage = null;
        graphQlReview = null; graphQlReviewLoaded = false; graphQlLoading = false; graphQlError = null;
        try
        {
            var value = await SendAsync<ReadDocumentExtractionDto>($"api/Documents/{requestedId}/extraction", HttpMethod.Get);

            if (Logger.IsEnabled(LogLevel.Debug)) Logger.LogDebug("Loaded document extraction response: {ResponseJson}", JsonSerializer.Serialize(value, JsonSerializerOptions.Web));

            if (!CanReview || disposed || requestedId != DocumentId || generation != documentLoadGeneration) return;

            var categoryPage = await SendAsync<Razor.Grid.GridResponse<ReadDocumentCategoryDto>>("api/DocumentCategory?page=1&pageSize=1000", HttpMethod.Get);
            var events = await SendAsync<List<ReadDocumentExtractionReviewEventDto>>($"api/Documents/{requestedId}/extraction/history", HttpMethod.Get);
            var matches = await LoadPartyMatchesAsync(requestedId);
            var candidates = await LoadInvoiceCandidatesAsync(requestedId);
            var relationships = await LoadDocumentRelationshipsAsync(requestedId);
            var relatedRecords = await LoadDocumentRelatedRecordsAsync(requestedId);
            if (!CanReview || disposed || requestedId != DocumentId || generation != documentLoadGeneration) return;
            documentRelationships = relationships ?? [];
            documentRelatedRecords = relatedRecords ?? [];
            relationshipsLoading = false;
            relatedRecordsLoading = false;
            categories = categoryPage?.Items ?? []; history = events ?? [];
            partyMatches = matches;
            invoiceCandidates = candidates ?? [];
            var candidate = invoiceCandidates.FirstOrDefault(c => c.DocumentId == requestedId);
            selectedInvoiceCandidateId = candidate?.Id;
            if (candidate is not null)
            {
                SyncInvoiceCandidateEdit(candidate);
            }
            else
            {
                lastSavedCandidate = null;
                validationReasonCodes = [];
            }

            await LoadSegmentsAsync(requestedId, value);
            var segmentExtraction = selectedSegmentId is { } segmentId
                ? await TryLoadSegmentExtractionAsync(requestedId, segmentId)
                : null;
            var effectiveExtraction = segmentExtraction ?? value;

            await LoadRunSelectionsAsync(requestedId, effectiveExtraction);
            comparedExtraction = SelectedComparedRunExtraction;
            ApplyExtractionState(effectiveExtraction, requestedId);
            await LoadNeighboursAsync();
            _ = LoadProposalsAsync();
        }
        catch (ReviewRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.NotFound)
        {
            ClearDocumentState();
        }
        catch (ReviewRequestException ex) { errorMessage = ErrorText(ex.Error); }
        catch (Exception) when (!disposed) { errorMessage = LanguageService.T("Documents.Extraction.LoadError"); }
        finally { if (generation == documentLoadGeneration) loading = false; }
    }

    private async Task LoadGraphQlReviewAsync()
    {
        if (!CanReview || DocumentId == Guid.Empty || graphQlLoading || disposed) return;

        var requestedId = DocumentId;
        graphQlLoading = true;
        graphQlReview = null;
        graphQlReviewLoaded = false;
        graphQlError = null;
        try
        {
            var review = await GraphQlReviewClient.LoadAsync(requestedId, lifetime.Token);
            if (!disposed && requestedId == DocumentId)
            {
                graphQlReview = review;
                graphQlReviewLoaded = true;
            }
        }
        catch (HttpRequestException ex)
        {
            if (!disposed && requestedId == DocumentId)
            {
                graphQlError = ex.StatusCode switch
                {
                    HttpStatusCode.Unauthorized => LanguageService.T("Documents.Review.GraphQl.Unauthorized"),
                    HttpStatusCode.Forbidden => LanguageService.T("Documents.Review.GraphQl.Forbidden"),
                    _ => LanguageService.T("Documents.Review.GraphQl.LoadError")
                };
            }
        }
        catch (JsonException)
        {
            if (!disposed && requestedId == DocumentId)
                graphQlError = LanguageService.T("Documents.Review.GraphQl.LoadError");
        }
        catch (InvalidOperationException)
        {
            if (!disposed && requestedId == DocumentId)
                    graphQlError = LanguageService.T("Documents.Review.GraphQl.LoadError");
                }
                catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
                {
                    return;
                }
                catch (OperationCanceledException)
                {
                    if (!disposed && requestedId == DocumentId)
                graphQlError = LanguageService.T("Documents.Review.GraphQl.LoadError");
        }
        finally
        {
            if (!disposed && requestedId == DocumentId)
                graphQlLoading = false;
        }
    }

    private async Task LoadProposalsAsync()
    {
        try { proposals = await ProposalClient.GetOpenProposalsAsync(lifetime.Token); }
        catch (Exception) when (!disposed) { proposals = []; }
    }

    private async Task OnProposalResolvedAsync()
    {
        dismissedProposalId = null;
        await LoadDocumentAsync();
    }

    private void DismissCurrentProposal()
    {
        dismissedProposalId = CurrentProposal?.Id;
        StateHasChanged();
    }

    private async Task<IReadOnlyList<ReadDocumentRelationshipDto>?> LoadDocumentRelationshipsAsync(Guid documentId)
    {
        relationshipsLoading = true;
        relationshipsError = null;
        try
        {
            return await SendAsync<List<ReadDocumentRelationshipDto>>($"api/DocumentRelationships/endpoint/{(int)DocumentRelationshipEndpointKind.Document}/{documentId}", HttpMethod.Get) ?? [];
        }
        catch (ReviewRequestException ex)
        {
            relationshipsError = ErrorText(ex.Error);
            return null;
        }
        catch (Exception) when (!disposed)
        {
            relationshipsError = LanguageService.T("Documents.Review.RequestFailed");
            return null;
        }
        finally
        {
            relationshipsLoading = false;
        }
    }

    private async Task<IReadOnlyList<ReadDocumentRelatedRecordDto>?> LoadDocumentRelatedRecordsAsync(Guid documentId)
    {
        relatedRecordsLoading = true;
        relatedRecordsError = null;
        try
        {
            return await SendAsync<List<ReadDocumentRelatedRecordDto>>($"api/DocumentRelationships/documents/{documentId}/records", HttpMethod.Get) ?? [];
        }
        catch (ReviewRequestException ex)
        {
            relatedRecordsError = ErrorText(ex.Error);
            return null;
        }
        catch (Exception) when (!disposed)
        {
            relatedRecordsError = LanguageService.T("Documents.Review.RequestFailed");
            return null;
        }
        finally
        {
            relatedRecordsLoading = false;
        }
    }

    private async Task ReviewDocumentRelationshipAsync(ReadDocumentRelationshipDto relationship, DocumentRelationshipDecision decision)
    {
        if (!CanReview || story150ReviewBusy || relationship.RowVersion == Guid.Empty) return;
        story150ReviewBusy = true;
        relationshipsError = null;
        try
        {
            var reviewed = await SendAsync<ReadDocumentRelationshipDto>($"api/DocumentRelationships/{relationship.Id}/review", HttpMethod.Put, new ReviewDocumentRelationshipDto
            {
                RowVersion = relationship.RowVersion,
                Decision = decision,
                Comment = relationshipReviewComment
            });
            if (reviewed is not null)
                documentRelationships = [.. documentRelationships.Select(r => r.Id == reviewed.Id ? reviewed : r)];
        }
        catch (ReviewRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.Conflict)
        {
            relationshipsError = ErrorText(ex.Error);
            var latest = await SendAsync<ReadDocumentRelationshipDto>($"api/DocumentRelationships/{relationship.Id}", HttpMethod.Get);
            if (latest is not null)
                documentRelationships = [.. documentRelationships.Select(r => r.Id == latest.Id ? latest : r)];
        }
        catch (ReviewRequestException ex)
        {
            relationshipsError = ErrorText(ex.Error);
        }
        finally
        {
            story150ReviewBusy = false;
        }
    }

    private Task ConfirmDocumentRelationshipAsync(ReadDocumentRelationshipDto relationship) => ReviewDocumentRelationshipAsync(relationship, DocumentRelationshipDecision.Confirm);
    private Task RejectDocumentRelationshipAsync(ReadDocumentRelationshipDto relationship) => ReviewDocumentRelationshipAsync(relationship, DocumentRelationshipDecision.Reject);

    private async Task ReviewDocumentRelatedRecordAsync(ReadDocumentRelatedRecordDto record, DocumentRecordStatus status)
    {
        if (!CanReview || story150ReviewBusy || record.RowVersion == Guid.Empty) return;
        if (status == DocumentRecordStatus.Confirmed && (record.RequiresTaxReview || record.Kind == DocumentRecordKind.GermanSelfBillingGutschrift))
        {
            relatedRecordsError = LanguageService.T("Documents.Relationships.GutschriftTaxReviewRequired");
            return;
        }
        story150ReviewBusy = true;
        relatedRecordsError = null;
        try
        {
            var reviewed = await SendAsync<ReadDocumentRelatedRecordDto>($"api/DocumentRelationships/records/{record.Id}/review", HttpMethod.Put, new ReviewDocumentRelatedRecordDto
            {
                RowVersion = record.RowVersion,
                Status = status,
                Direction = record.Direction,
                ReferenceNumber = record.ReferenceNumber,
                Comment = relatedRecordReviewComment
            });
            if (reviewed is not null)
                documentRelatedRecords = [.. documentRelatedRecords.Select(r => r.Id == reviewed.Id ? reviewed : r)];
        }
        catch (ReviewRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.Conflict)
        {
            relatedRecordsError = ErrorText(ex.Error);
            var latest = await SendAsync<ReadDocumentRelatedRecordDto>($"api/DocumentRelationships/records/{record.Id}", HttpMethod.Get);
            if (latest is not null)
                documentRelatedRecords = [.. documentRelatedRecords.Select(r => r.Id == latest.Id ? latest : r)];
        }
        catch (ReviewRequestException ex)
        {
            relatedRecordsError = ErrorText(ex.Error);
        }
        finally
        {
            story150ReviewBusy = false;
        }
    }

    private Task ConfirmDocumentRelatedRecordAsync(ReadDocumentRelatedRecordDto record) => ReviewDocumentRelatedRecordAsync(record, DocumentRecordStatus.Confirmed);
    private Task RejectDocumentRelatedRecordAsync(ReadDocumentRelatedRecordDto record) => ReviewDocumentRelatedRecordAsync(record, DocumentRecordStatus.Rejected);

    private string RelationshipKindText(DocumentRelationshipKind kind) => LanguageService.T($"Documents.Relationships.Kind.{kind}");
    private string RelationshipStatusText(DocumentRelationshipStatus status) => LanguageService.T($"Documents.Relationships.Status.{status}");
    private string RelationshipDecisionText(DocumentRelationshipDecision decision) => LanguageService.T($"Documents.Relationships.Decision.{decision}");
    private string RecordKindText(DocumentRecordKind kind) => LanguageService.T($"Documents.Relationships.RecordKind.{kind}");
    private string RecordStatusText(DocumentRecordStatus status) => LanguageService.T($"Documents.Relationships.RecordStatus.{status}");
    private string RecordDirectionText(DocumentRecordDirection direction) => LanguageService.T($"Documents.Relationships.RecordDirection.{direction}");

    private async Task<ReadDocumentPartyMatchesResultDto?> LoadPartyMatchesAsync(Guid documentId)
    {
        partyMatchesLoading = true;
        partyMatchesError = null;
        try
        {
            var test = await SendAsync<ReadDocumentPartyMatchesResultDto>($"api/DocumentParties/document/{documentId}", HttpMethod.Get);

            var json = JsonSerializer.Serialize(test, JsonSerializerOptions.Web);

            return test;
        }
        catch (ReviewRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.NotFound)
        {
            return new ReadDocumentPartyMatchesResultDto { DocumentId = documentId, Matches = [] };
        }
        catch (ReviewRequestException ex)
        {
            partyMatchesError = ErrorText(ex.Error);
            return null;
        }
        catch (Exception) when (!disposed)
        {
            partyMatchesError = LanguageService.T("Documents.Review.RequestFailed");
            return null;
        }
        finally { partyMatchesLoading = false; }
    }

    private async Task ApplyPartyDecisionAsync(ReadDocumentPartyMatchDto match, DocumentPartyMatchDecision decision)
    {
        if (!CanReviewPartyMatches || extraction is null || partyMatches is null || match.CandidateId == Guid.Empty) return;
        await MutateAsync(async () =>
        {
            await SendAsync<object>($"api/DocumentParties/document/{DocumentId}/decision", HttpMethod.Post, new ReviewDocumentPartyMatchDecisionDto
            {
                CandidateId = match.CandidateId,
                Decision = decision,
                RowVersion = partyMatches.RowVersion
            });
        }, false);
    }

    private Task ConfirmPartyMatchAsync(ReadDocumentPartyMatchDto match) => ApplyPartyDecisionAsync(match, DocumentPartyMatchDecision.Confirm);

    private Task RejectPartyMatchAsync(ReadDocumentPartyMatchDto match) => ApplyPartyDecisionAsync(match, DocumentPartyMatchDecision.Reject);

    private static Color PartyStatusColor(DocumentPartyMatchStatus status) => status switch
    {
        DocumentPartyMatchStatus.Confirmed => Color.Success,
        DocumentPartyMatchStatus.Rejected => Color.Error,
        _ => Color.Warning
    };

    private string PartyRoleText(DocumentPartyRole role)
    {
        var key = $"Documents.Party.Role.{role}";
        var text = LanguageService.T(key);
        return string.Equals(text, key, StringComparison.Ordinal) ? role.ToString() : text;
    }

    private string PartyStatusText(DocumentPartyMatchStatus status)
    {
        var key = $"Documents.Party.Status.{status}";
        var text = LanguageService.T(key);
        return string.Equals(text, key, StringComparison.Ordinal) ? status.ToString() : text;
    }

    private string? PartyExplanationText(string? explanationCode)
    {
        if (string.IsNullOrWhiteSpace(explanationCode)) return null;
        var code = explanationCode.Trim();
        var key = $"Documents.Party.Explanation.{code}";
        var text = LanguageService.T(key);
        return string.Equals(text, key, StringComparison.Ordinal) ? code : text;
    }

    private string PartyEvidenceKindText(DocumentPartyIdentifierKind kind)
    {
        var key = $"Documents.Party.IdentifierKind.{kind}";
        var text = LanguageService.T(key);
        return string.Equals(text, key, StringComparison.Ordinal) ? kind.ToString() : text;
    }

    private async Task CreateOrRetryInvoiceCandidateAsync()
    {
        if (!CanCreateInvoiceCandidate || extraction is null || isSubmitting) return;
        isSubmitting = true;
        try
        {
            var created = await SendAsync<ReadDocumentInvoiceCandidateDto>(
                $"api/DocumentInvoiceCandidates/document/{DocumentId}", HttpMethod.Post);
            if (created is null)
            {
                await ReloadInvoiceCandidatesAsync(selectedInvoiceCandidateId ?? Guid.Empty);
                return;
            }
            if (created.DocumentId != DocumentId || created.RowVersion == Guid.Empty)
            {
                await ReloadInvoiceCandidatesAsync(created.Id);
                return;
            }
            ApplyInvoiceCandidateResult(created);
        }
        catch (ReviewRequestException ex)
        {
            SetInvoiceCandidatesError(ex.Error);
        }
        finally
        {
            isSubmitting = false;
        }
    }


    private async Task ReconcileInvoiceCandidateAsync()
    {
        if (!CanReconcileInvoiceCandidate || CurrentInvoiceCandidate is not { } candidate || isSubmitting) return;
        isSubmitting = true;
        try
        {
            var reconciled = await SendAsync<ReadDocumentInvoiceCandidateDto>(
                $"api/DocumentInvoiceCandidates/document/{DocumentId}/reconcile/{candidate.RowVersion}", HttpMethod.Post);
            if (reconciled is null)
            {
                await ReloadInvoiceCandidatesAsync(candidate.Id);
                return;
            }
            if (reconciled.DocumentId != DocumentId || reconciled.RowVersion == Guid.Empty)
            {
                await ReloadInvoiceCandidatesAsync(candidate.Id);
                return;
            }
            ApplyInvoiceCandidateResult(reconciled);
        }
        catch (ReviewRequestException ex)
        {
            SetInvoiceCandidatesError(ex.Error);
        }
        finally
        {
            isSubmitting = false;
        }
    }


    private async Task ReviewInvoiceCandidateAsync()
    {
        if (!CanReviewInvoiceCandidate || CurrentInvoiceCandidate is not { } activeCandidate || isSubmitting) return;
        if (activeCandidate.RowVersion == Guid.Empty) return;

        isSubmitting = true;
        try
        {
            var body = new ReviewDocumentInvoiceCandidateDto
            {
                CandidateId = activeCandidate.Id,
                RowVersion = activeCandidate.RowVersion,
                Decision = invoiceCandidateEdit.Decision,
                Kind = invoiceCandidateEdit.Kind,
                InvoiceNumber = invoiceCandidateEdit.InvoiceNumber,
                InvoiceDate = invoiceCandidateEdit.InvoiceDate,
                DueDate = invoiceCandidateEdit.DueDate,
                Currency = invoiceCandidateEdit.Currency,
                NetAmount = invoiceCandidateEdit.NetAmount,
                TaxAmount = invoiceCandidateEdit.TaxAmount,
                GrossAmount = invoiceCandidateEdit.GrossAmount,
                IssuerName = invoiceCandidateEdit.IssuerName,
                IssuerPartyId = invoiceCandidateEdit.IssuerPartyId,
                RecipientName = invoiceCandidateEdit.RecipientName,
                RecipientPartyId = invoiceCandidateEdit.RecipientPartyId,
                Comment = invoiceCandidateEdit.Comment,
                Lines = invoiceCandidateEdit.Lines,
                TaxBreakdowns = invoiceCandidateEdit.TaxBreakdowns
            };

            try
            {
                var response = await SendAsync<ReadDocumentInvoiceCandidateDto>(
                    $"api/DocumentInvoiceCandidates/document/{DocumentId}/review", HttpMethod.Put, body);
                if (response is null)
                {
                    await ReloadInvoiceCandidatesAsync(activeCandidate.Id);
                    return;
                }
                if (response.DocumentId != DocumentId || response.RowVersion == Guid.Empty)
                {
                    await ReloadInvoiceCandidatesAsync(activeCandidate.Id);
                    return;
                }
                ApplyInvoiceCandidateResult(response);
            }
            catch (ReviewRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.Conflict)
            {
                var preservedEdit = new ReviewDocumentInvoiceCandidateDto
                {
                    Decision = invoiceCandidateEdit.Decision,
                    Kind = invoiceCandidateEdit.Kind,
                    InvoiceNumber = invoiceCandidateEdit.InvoiceNumber,
                    InvoiceDate = invoiceCandidateEdit.InvoiceDate,
                    DueDate = invoiceCandidateEdit.DueDate,
                    Currency = invoiceCandidateEdit.Currency,
                    NetAmount = invoiceCandidateEdit.NetAmount,
                    TaxAmount = invoiceCandidateEdit.TaxAmount,
                    GrossAmount = invoiceCandidateEdit.GrossAmount,
                    IssuerName = invoiceCandidateEdit.IssuerName,
                    IssuerPartyId = invoiceCandidateEdit.IssuerPartyId,
                    RecipientName = invoiceCandidateEdit.RecipientName,
                    RecipientPartyId = invoiceCandidateEdit.RecipientPartyId,
                    Comment = invoiceCandidateEdit.Comment,
                    Lines = invoiceCandidateEdit.Lines,
                    TaxBreakdowns = invoiceCandidateEdit.TaxBreakdowns
                };

                SetInvoiceCandidatesError(ex.Error);
                await ReloadInvoiceCandidatesAsync(activeCandidate.Id);

                invoiceCandidateEdit.Decision = preservedEdit.Decision;
                invoiceCandidateEdit.Kind = preservedEdit.Kind;
                invoiceCandidateEdit.InvoiceNumber = preservedEdit.InvoiceNumber;
                invoiceCandidateEdit.InvoiceDate = preservedEdit.InvoiceDate;
                invoiceCandidateEdit.DueDate = preservedEdit.DueDate;
                invoiceCandidateEdit.Currency = preservedEdit.Currency;
                invoiceCandidateEdit.NetAmount = preservedEdit.NetAmount;
                invoiceCandidateEdit.TaxAmount = preservedEdit.TaxAmount;
                invoiceCandidateEdit.GrossAmount = preservedEdit.GrossAmount;
                invoiceCandidateEdit.IssuerName = preservedEdit.IssuerName;
                invoiceCandidateEdit.IssuerPartyId = preservedEdit.IssuerPartyId;
                invoiceCandidateEdit.RecipientName = preservedEdit.RecipientName;
                invoiceCandidateEdit.RecipientPartyId = preservedEdit.RecipientPartyId;
                invoiceCandidateEdit.Comment = preservedEdit.Comment;
                invoiceCandidateEdit.Lines = preservedEdit.Lines;
                invoiceCandidateEdit.TaxBreakdowns = preservedEdit.TaxBreakdowns;
                if (CurrentInvoiceCandidate is { } refreshed)
                    invoiceCandidateEdit.RowVersion = refreshed.RowVersion;
            }
            catch (ReviewRequestException ex)
            {
                SetInvoiceCandidatesError(ex.Error);
            }
        }
        finally
        {
            isSubmitting = false;
        }
    }


    private async Task RetryInvoiceCandidateLoadAsync()
    {
        if (!CanRetryInvoiceCandidateLoad) return;
        await ReloadInvoiceCandidatesAsync(selectedInvoiceCandidateId ?? Guid.Empty);
    }

    private void SelectInvoiceCandidate(Guid candidateId)
    {
        var candidate = invoiceCandidates.FirstOrDefault(c => c.Id == candidateId && c.DocumentId == DocumentId);
        if (candidate is null) return;
        ApplyInvoiceCandidateResult(candidate);
    }

    private async Task LoadNeighboursAsync()
    {
        if (extraction is not null)
        {
            var outsideActiveFacet = activeFacet switch
            {
                DocumentReviewFacet.Pending => extraction.ApprovalStatus != DocumentApprovalStatus.Pending,
                DocumentReviewFacet.Approved => extraction.ApprovalStatus != DocumentApprovalStatus.Approved,
                DocumentReviewFacet.Rejected => extraction.ApprovalStatus != DocumentApprovalStatus.Rejected,
                _ => false
            };
            if (outsideActiveFacet)
            {
                neighbours = null;
                return;
            }
        }

        try
        {
            neighbours = await SendAsync<DocumentReviewNeighbours>($"api/Documents/{DocumentId}/review/neighbours?facet={activeFacet}", HttpMethod.Get);
        }
        catch (ReviewRequestException ex) when (ex.Error.Status == 404)
        {
            neighbours = null;
        }
    }

    private void ChangeCategory(Guid? value)
    {
        if (Locked || busy || !CanReview) return;
        categoryId = value;
        UpdateDirty();
    }
    private void FieldChanged(ReviewFieldChange<ReadDocumentExtractedFieldDto> change)
    {
        if (Locked || busy || !CanReview) return;
        var values = JsonSerializer.Deserialize<string?[]>(change.Value ?? "[]");
        if (values is not { Length: 2 }) return;
        SyncFieldEdit(change.Field.Id, values[0] ?? "", values[1]);
        UpdateDirty();
    }

    private void SyncFieldEdit(Guid fieldId, string value, string? normalizedValue)
    {
        if (extraction is null) return;
        var flatField = extraction.Fields.FirstOrDefault(f => f.Id == fieldId);
        if (flatField is not null)
        {
            flatField.Value = value;
            flatField.NormalizedValue = normalizedValue;
            SyncChildEdit(flatField, fieldId, value, normalizedValue);
        }
        foreach (var field in extraction.Fields) SyncChildEdit(field, fieldId, value, normalizedValue);
    }

    private static void SyncChildEdit(ReadDocumentExtractedFieldDto field, Guid fieldId, string value, string? normalizedValue)
    {
        if (field.Id == fieldId)
        {
            field.Value = value;
            field.NormalizedValue = normalizedValue;
        }
        foreach (var child in field.Children) SyncChildEdit(child, fieldId, value, normalizedValue);
    }

    private static string FieldDraft(ReadDocumentExtractedFieldDto field) => JsonSerializer.Serialize(new string?[] { field.Value, field.NormalizedValue });
    private void ChangeSuggestedCategory(string? value)
    {
        if (Locked || busy || !CanReview || extraction is null) return;
        extraction.SuggestedCategoryName = value;
        UpdateDirty();
    }
    private bool IsFieldVisible(ReadDocumentExtractedFieldDto field) => !hideConfirmedFields || !field.IsConfirmed;
    private bool HasVisibleParent(ReadDocumentExtractedFieldDto field)
    {
        var parentId = parents.GetValueOrDefault(field.Id);
        if (parentId is null) return false;
        var parent = OrderedFields.FirstOrDefault(f => f.Id == parentId.Value);
        return parent is not null && IsFieldVisible(parent);
    }
    private void SetHideConfirmedFields(bool value)
    {
        hideConfirmedFields = value;
        if (hideConfirmedFields && SelectedField?.IsConfirmed == true) SelectAdjacentVisibleField(SelectedField.Id);
    }
    private void SelectAdjacentVisibleField(Guid currentFieldId)
    {
        var allFields = OrderedFields.ToList();
        if (allFields.Count == 0) { selectedFieldKey = null; return; }
        var visibleFields = allFields.Where(IsFieldVisible).ToList();
        if (visibleFields.Count == 0) { selectedFieldKey = null; return; }
        var currentIndex = allFields.FindIndex(f => f.Id == currentFieldId);
        var next = visibleFields.FirstOrDefault(f => allFields.IndexOf(f) > currentIndex)
            ?? visibleFields.LastOrDefault(f => allFields.IndexOf(f) < currentIndex)
            ?? visibleFields[0];
        selectedFieldKey = DocumentReviewMapping.Key(next);
    }
    private void UpdateDirty() => dirty = categoryId != originalCategoryId || extraction?.SuggestedCategoryName != originalSuggestedCategoryName || extraction?.Fields.Any(f =>
        originalValues.TryGetValue(f.Id, out var original) && (original.Value != f.Value || original.Normalized != f.NormalizedValue)) == true;
    private bool IsEdited(ReadDocumentExtractedFieldDto field) => field.IsEdited || originalValues.TryGetValue(field.Id, out var original)
        && (field.Value != original.Value || field.NormalizedValue != original.Normalized);
    private async Task SelectField(object? key)
    {
        selectedFieldKey = key?.ToString();
        pendingSelectedFieldScroll = !string.IsNullOrWhiteSpace(selectedFieldKey);
        pendingSelectedFieldAncestorKeys = [];

        if (SelectedField is { } field)
        {
            var ancestors = new List<ReadDocumentExtractedFieldDto>();
            for (var parent = parents.GetValueOrDefault(field.Id); parent is { } id; parent = parents.GetValueOrDefault(id))
                if (extraction?.Fields.FirstOrDefault(f => f.Id == id) is { } ancestor) ancestors.Add(ancestor);

            var orderedAncestors = ancestors.AsEnumerable().Reverse().ToArray();
            pendingSelectedFieldAncestorKeys = [.. orderedAncestors.Select(DocumentReviewMapping.Key)];

            if (lineItemsTree is not null)
                foreach (var ancestor in orderedAncestors) await lineItemsTree.SetExpandedAsync(ancestor, true);
        }

        if (pendingSelectedFieldScroll) await InvokeAsync(StateHasChanged);
    }
    private Task SelectOverlay(string? key) => SelectField(key);

    private async Task SelectSegmentAsync(Guid? segmentId)
    {
        if (!CanReview || disposed || segmentBusy || loading)
            return;

        if (segmentId is null || !segments.Any(s => s.Id == segmentId.Value))
            return;

        if (selectedSegmentId == segmentId)
            return;

        segmentBusy = true;
        segmentError = null;
        try
        {
            selectedSegmentId = segmentId;
            segmentHistory = await LoadSegmentHistoryAsync(segmentId.Value);
            ResetSegmentBoundaryDraft();

            if (DocumentId != Guid.Empty)
            {
                var segmentExtraction = await TryLoadSegmentExtractionAsync(DocumentId, segmentId.Value);
                if (segmentExtraction is not null)
                {
                    await LoadRunSelectionsAsync(DocumentId, segmentExtraction);
                    comparedExtraction = SelectedComparedRunExtraction;
                    ApplyExtractionState(segmentExtraction, DocumentId);
                }
            }
        }
        finally
        {
            segmentBusy = false;
            if (!disposed) await InvokeAsync(StateHasChanged);
        }
    }

    private Task SetSourceModeAsync(ReviewEvidenceSourceMode mode)
    {
        sourceMode = mode;
        return InvokeAsync(StateHasChanged);
    }

    private IEnumerable<ReadDocumentExtractedFieldDto> XmlEvidenceFields => extraction?.Fields
        .Where(f => !string.IsNullOrWhiteSpace(f.XmlPath))
        .OrderBy(f => f.SortOrder)
        .ThenBy(f => f.FieldKey)
        ?? Enumerable.Empty<ReadDocumentExtractedFieldDto>();

    private string? SelectedFieldXmlPath => SelectedField?.XmlPath;

    private IEnumerable<DocumentFieldRegion> SelectedFieldRegions => SelectedField?.Regions ?? [];

    private IEnumerable<DocumentFieldSpanDto> SelectedFieldSpans => SelectedField switch
    {
        null => [],
        { Spans.Count: > 0 } selected => selected.Spans,
        { SpanOffset: >= 0, SpanLength: > 0 } selected => [new DocumentFieldSpanDto { Offset = selected.SpanOffset!.Value, Length = selected.SpanLength!.Value }],
        _ => []
    };

    private IEnumerable<DocumentReviewHint> ReviewChecks =>
        extraction?.Hints ?? [];

    private Task SelectTreeField(ReadDocumentExtractedFieldDto field) => SelectField(DocumentReviewMapping.Key(field));
    private Task SelectTreeFields(IReadOnlyCollection<ReadDocumentExtractedFieldDto> fields) =>
        SelectField(fields.FirstOrDefault() is { } field ? DocumentReviewMapping.Key(field) : null);
    private IEnumerable<ReviewHint> FieldHints(ReadDocumentExtractedFieldDto field) =>
        DocumentReviewMapping.Hints(extraction!, field).Select(h => new ReviewHint { Severity = HintSeverity(h), Text = TranslateHint(h) });
    private ReadDocumentFieldDefinitionDto? Definition(ReadDocumentExtractedFieldDto field) =>
        fieldDefinitions.GetValueOrDefault(field.Id) ?? field.Definition;
    private string FieldLabel(ReadDocumentExtractedFieldDto field) => field.LabelKey ?? Definition(field)?.LabelKey ?? field.FieldKey;
    private string? FieldGroup(ReadDocumentExtractedFieldDto field) => (field.Group ?? Definition(field)?.Group)?.ToString();
    private int FieldGroupOrder(ReadDocumentExtractedFieldDto field) => Definition(field)?.SortOrder ?? field.SortOrder;
    private static Severity HintSeverity(DocumentReviewHint hint) => hint.Severity switch
    {
        DocumentReviewHintSeverity.Error => Severity.Error,
        DocumentReviewHintSeverity.Warning => Severity.Warning,
        _ => Severity.Info
    };
    private string TranslateHint(DocumentReviewHint hint) => LanguageService.T(hint.Code, hint.Args ?? hint.Arguments ?? []);
    private static string? ClassificationPromptKeyFor(bool isUnknownClassification, bool isMixedClassification, string? classificationOutcome)
    {
        if (isMixedClassification) return "Documents.Review.ClassificationPrompt.Mixed";
        if (isUnknownClassification) return "Documents.Review.ClassificationPrompt.Unknown";
        return classificationOutcome?.Trim().ToLowerInvariant() switch
        {
            "ambiguous" => "Documents.Review.ClassificationPrompt.Ambiguous",
            _ => null
        };
    }
    private string ClassificationOutcomeText(string? classificationOutcome)
    {
        if (string.IsNullOrWhiteSpace(classificationOutcome)) return string.Empty;
        var outcome = classificationOutcome.Trim();
        var key = $"Documents.Review.ClassificationOutcome.{outcome}";
        return LanguageService.T(key);
    }

    private static Color QueueOutcomeColor(DocumentReviewQueueItem document) => document.ClassificationOutcome?.Trim().ToLowerInvariant() switch
    {
        "unknown" => Color.Warning,
        "ambiguous" => Color.Warning,
        "mixed" => Color.Warning,
        "unsupported" => Color.Error,
        _ => Color.Success
    };

    private string? ClassificationReasonText(string? classificationReasonCode)
    {
        if (string.IsNullOrWhiteSpace(classificationReasonCode)) return null;
        var reasonCode = classificationReasonCode.Trim();
        var key = $"Documents.Review.ClassificationReason.{reasonCode}";
        var translated = LanguageService.T(key);
        return string.Equals(translated, key, StringComparison.Ordinal) ? reasonCode : translated;
    }

    private string ProviderText(string? provider)
    {
        if (string.IsNullOrWhiteSpace(provider))
            return LanguageService.T("Documents.Review.Provenance.Provider.Unknown");

        var trimmed = provider.Trim();
        var key = $"Documents.Review.Provenance.Provider.{trimmed}";
        var translated = LanguageService.T(key);
        return string.Equals(translated, key, StringComparison.Ordinal) ? trimmed : translated;
    }

    private string RoutingReasonText(string? routingReason)
    {
        if (string.IsNullOrWhiteSpace(routingReason))
            return LanguageService.T("Documents.Review.Provenance.Routing.Unknown");

        var trimmed = routingReason.Trim();
        var key = $"Documents.Review.Provenance.Routing.{trimmed}";
        var translated = LanguageService.T(key);
        return string.Equals(translated, key, StringComparison.Ordinal) ? trimmed : translated;
    }

    private string SourceContentVersionText(string? sourceContentVersion) =>
        string.IsNullOrWhiteSpace(sourceContentVersion)
            ? LanguageService.T("Documents.Review.Provenance.Unavailable")
            : sourceContentVersion.Trim();

    private IReadOnlyList<string> EvidenceDiagnostics
    {
        get
        {
            if (extraction is null)
                return [];

            var diagnostics = new List<string>();
            var reasonSignals = new List<string>();

            if (!string.IsNullOrWhiteSpace(extraction.ClassificationReasonCode))
                reasonSignals.Add(extraction.ClassificationReasonCode);

            reasonSignals.AddRange(extraction.Hints.Select(h => h.Code));

            if (reasonSignals.Any(code => ContainsDiagnosticToken(code, "unsupported", "profile_unsupported", "not_supported")))
                diagnostics.Add(LanguageService.T("Documents.Review.Diagnostics.UnsupportedProfile"));

            if (reasonSignals.Any(code => ContainsDiagnosticToken(code, "malformed", "invalid_xml", "parse", "schema_invalid")))
                diagnostics.Add(LanguageService.T("Documents.Review.Diagnostics.MalformedStructuredInput"));

            if (reasonSignals.Any(code => ContainsDiagnosticToken(code, "conflict", "mismatch", "source_conflict", "pdf_xml")))
                diagnostics.Add(LanguageService.T("Documents.Review.Diagnostics.SourceConflict"));

            if (HasSourceConflictSignals && !HasSourceConflictResolutionCapability)
                diagnostics.Add(LanguageService.T("Documents.Workspace.CapabilityUnavailable"));

            return diagnostics;
        }
    }

    private bool HasSourceConflictSignals => extraction is not null &&
        (!string.IsNullOrWhiteSpace(extraction.ClassificationReasonCode) && ContainsDiagnosticToken(extraction.ClassificationReasonCode, "conflict", "mismatch", "source_conflict", "pdf_xml")
        || extraction.Hints.Any(h => ContainsDiagnosticToken(h.Code, "conflict", "mismatch", "source_conflict", "pdf_xml")));

    private static bool HasSourceConflictResolutionCapability => false;

    private static bool ContainsDiagnosticToken(string? value, params string[] tokens)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var normalized = value.Trim();
        return tokens.Any(token => normalized.Contains(token, StringComparison.OrdinalIgnoreCase));
    }

    private string MonetaryAccountingStatusText(DocumentAccountingValueStatus status) => LanguageService.T($"Documents.Monetary.AccountingStatus.{status}");

    private string MonetaryAggregateKindText(DocumentMonetaryAggregateKind kind) => LanguageService.T($"Documents.Monetary.AggregateKind.{kind}");

    private string MonetaryReasonText(string reasonCode)
    {
        if (string.IsNullOrWhiteSpace(reasonCode)) return string.Empty;
        var key = $"Documents.Monetary.Reason.{reasonCode}";
        var translated = LanguageService.T(key);
        return string.Equals(translated, key, StringComparison.Ordinal) ? reasonCode : translated;
    }

    private string MonetaryCandidateText(decimal? amount, string? currency)
    {
        if (amount is not { } value || string.IsNullOrWhiteSpace(currency)) return LanguageService.T("Documents.Monetary.UnavailableCandidate");
        return $"{value.ToString("0.########", System.Globalization.CultureInfo.InvariantCulture)} {currency.Trim().ToUpperInvariant()}";
    }

    private string MonetaryAuthoritativeText(ReadDocumentExtractionDto extraction)
    {
        if (extraction.AccountingValueStatus != DocumentAccountingValueStatus.Authoritative)
            return LanguageService.T("Documents.Monetary.AuthoritativeUnavailable");
        if (extraction.AuthoritativeTotalAmount is not { } amount || string.IsNullOrWhiteSpace(extraction.AuthoritativeCurrency))
            return LanguageService.T("Documents.Monetary.AuthoritativeUnavailable");
        return $"{amount.ToString("0.########", System.Globalization.CultureInfo.InvariantCulture)} {extraction.AuthoritativeCurrency.Trim().ToUpperInvariant()}";
    }

    private string? MonetaryFieldText(ReadDocumentExtractedFieldDto field)
    {
        if (field.MonetaryAmount is not { } amount || string.IsNullOrWhiteSpace(field.MonetaryCurrency)) return null;
        return $"{amount.ToString("0.########", System.Globalization.CultureInfo.InvariantCulture)} {field.MonetaryCurrency.Trim().ToUpperInvariant()}";
    }
    private static IEnumerable<KeyValuePair<string, JsonElement>> HistoryValues(ReadDocumentExtractionReviewEventDto entry)
    {
        if (!entry.Data.ContainsKey("eventType") && entry.EventType is { } eventType)
            yield return new KeyValuePair<string, JsonElement>("eventType", JsonSerializer.SerializeToElement(eventType.ToString()));
        if (!entry.Data.ContainsKey("decisionSource") && entry.DecisionSource is { } decisionSource)
            yield return new KeyValuePair<string, JsonElement>("decisionSource", JsonSerializer.SerializeToElement(decisionSource.ToString()));
        if (!entry.Data.ContainsKey("previousStatus") && entry.PreviousStatus is { } previousStatus)
            yield return new KeyValuePair<string, JsonElement>("previousStatus", JsonSerializer.SerializeToElement(previousStatus.ToString()));
        if (!entry.Data.ContainsKey("newStatus") && entry.NewStatus is { } newStatus)
            yield return new KeyValuePair<string, JsonElement>("newStatus", JsonSerializer.SerializeToElement(newStatus.ToString()));
        if (!entry.Data.ContainsKey("policyVersion") && !string.IsNullOrWhiteSpace(entry.PolicyVersion))
            yield return new KeyValuePair<string, JsonElement>("policyVersion", JsonSerializer.SerializeToElement(entry.PolicyVersion));
        if (!entry.Data.ContainsKey("classificationConfidence") && entry.ClassificationConfidence is { } classificationConfidence)
            yield return new KeyValuePair<string, JsonElement>("classificationConfidence", JsonSerializer.SerializeToElement(classificationConfidence));
        if (!entry.Data.ContainsKey("classificationThreshold") && entry.ClassificationThreshold is { } classificationThreshold)
            yield return new KeyValuePair<string, JsonElement>("classificationThreshold", JsonSerializer.SerializeToElement(classificationThreshold));
        if (!entry.Data.ContainsKey("fieldConfidenceThreshold") && entry.FieldConfidenceThreshold is { } fieldConfidenceThreshold)
            yield return new KeyValuePair<string, JsonElement>("fieldConfidenceThreshold", JsonSerializer.SerializeToElement(fieldConfidenceThreshold));
        foreach (var value in entry.Data)
            yield return value;
    }
    private string FormatHistoryValue(string key, JsonElement value)
    {
        var text = value.ToString();
        if (value.ValueKind is not (JsonValueKind.String or JsonValueKind.Number)) return text;
        if (key.Equals("eventType", StringComparison.OrdinalIgnoreCase))
            return LanguageService.T($"Documents.Review.History.EventType.{text}");
        if (key.Equals("severity", StringComparison.OrdinalIgnoreCase))
            return LanguageService.T($"Documents.Review.History.Severity.{text}");
        if (key.Equals("decisionSource", StringComparison.OrdinalIgnoreCase))
            return LanguageService.T($"Documents.Review.History.DecisionSource.{text}");
        if (key.Equals("previousStatus", StringComparison.OrdinalIgnoreCase) || key.Equals("newStatus", StringComparison.OrdinalIgnoreCase))
            return LanguageService.T($"Documents.Review.{text}");
        return key.Equals("code", StringComparison.OrdinalIgnoreCase) ? LanguageService.T(text) : text;
    }
    private string ErrorText(ApiErrorResponse error) => error.Status == 409
        ? LanguageService.T("documents.extraction_concurrency_conflict")
        : string.Join(Environment.NewLine,
        error.Errors is { Count: > 0 } ? error.Errors.Select(e => LanguageService.T(e.Code ?? "Documents.Review.RequestFailed", e.State ?? new { })) :
        [LanguageService.T(error.Error ?? "Documents.Review.RequestFailed")]);

    private UpdateDocumentExtractionDto SaveBody(DocumentApprovalStatus? decision = null) => new()
    {
        CategoryId = categoryId,
        SuggestedCategoryName = extraction!.SuggestedCategoryName,
        RowVersion = extraction.RowVersion,
        Decision = decision,
        Fields = [.. extraction.Fields.Select(f => new UpdateDocumentExtractedFieldDto
        {
            Id = f.Id,
            Value = f.Value,
            NormalizedValue = f.NormalizedValue,
            Path = f.Path,
            ParentFieldId = f.ParentFieldId,
            ParentPath = f.ParentPath
        })]
    };

    private Task SaveAsync() => MutateAsync(async () =>
        await SendAsync<object>($"api/Documents/{DocumentId}/extraction", HttpMethod.Put, SaveBody()), false);

    private async Task ApproveAsync()
    {
        if (!CanApprove) return;
        await MutateAsync(async () => await SendAsync<object>($"api/Documents/{DocumentId}/extraction/approve",
            HttpMethod.Post,
            new ReviewDocumentExtractionDto
            {
                RowVersion = extraction!.RowVersion
            }), true);
    }

    private async Task OpenRejectAsync()
    {
        if (!CanReview || Locked || busy || extraction is null) return;
        busy = true;
        DialogResult? result;
        try
        {
            var dialog = await Dialogs.ShowAsync<DocumentRejectDialog>(LanguageService.T("Documents.Extraction.Reject"));
            result = await dialog.Result;
        }
        finally { busy = false; await InvokeAsync(StateHasChanged); }
        if (result is { Canceled: false, Data: RejectDocumentExtractionRequest body } && !Locked && !busy)
        {
            await MutateAsync(async () =>
            {
                await SaveDraftBeforeActionAsync();
                body.RowVersion = extraction!.RowVersion;
                await SendAsync<object>($"api/Documents/{DocumentId}/extraction/reject", HttpMethod.Post, body);
            }, true);
        }
    }

    private async Task OpenMetadataDialogAsync()
    {
        if (extraction is null)
            return;

        showHeaderToolsPanel = false;

        var parameters = new DialogParameters<DocumentReviewMetadataDialog>
        {
            { x => x.Extraction, extraction },
            { x => x.UnknownProvenance, SelectedPrimaryRunOption?.UnknownProvenance == true },
            { x => x.EvidenceDiagnostics, EvidenceDiagnostics.ToArray() }
        };

        var options = new DialogOptions
        {
            FullWidth = true,
            MaxWidth = MaxWidth.Large,
            CloseButton = true
        };

        await Dialogs.ShowAsync<DocumentReviewMetadataDialog>(
            LanguageService.T("Documents.Review.Metadata.Title"),
            parameters,
            options);
    }

    private async Task OpenChecksDialogAsync()
    {
        if (extraction is null)
            return;

        showHeaderToolsPanel = false;
        var checks = ReviewChecks.Select(check => new ReviewCheckDialogItem
        {
            Severity = HintSeverity(check),
            Text = TranslateHint(check)
        }).ToArray();

        var parameters = new DialogParameters<DocumentReviewChecksDialog>
        {
            { x => x.ApprovalSeverity, CanApprove ? Severity.Success : Severity.Warning },
            { x => x.ApprovalText, LanguageService.T(ApprovalBlockKey) },
            { x => x.Diagnostics, EvidenceDiagnostics.ToArray() },
            { x => x.Checks, checks }
        };

        await Dialogs.ShowAsync<DocumentReviewChecksDialog>(LanguageService.T("Documents.Review.Checks"), parameters, new DialogOptions
        {
            FullWidth = true,
            MaxWidth = MaxWidth.Large,
            CloseButton = true
        });
    }

    private async Task OpenComparisonDialogAsync()
    {
        showHeaderToolsPanel = false;

        var items = runDiffs.Select(diff => new ReviewComparisonDialogItem
        {
            DiffColor = RunDiffColor(diff.Kind),
            DiffTypeText = RunDiffTypeText(diff.Kind),
            FieldLabel = RunDiffFieldLabel(diff),
            BaseValueText = RunDiffValueText(diff.BaseValue, diff.BaseNormalizedValue),
            ComparedValueText = RunDiffValueText(diff.ComparedValue, diff.ComparedNormalizedValue),
            SourceVersionText = $"{LanguageService.T("Documents.Review.Provenance.SourceContentVersion")}: {SourceContentVersionText(diff.BaseSourceContentVersion)} -> {SourceContentVersionText(diff.ComparedSourceContentVersion)}"
        }).ToArray();

        var parameters = new DialogParameters<DocumentReviewComparisonDialog>
        {
            { x => x.Items, items }
        };

        await Dialogs.ShowAsync<DocumentReviewComparisonDialog>(LanguageService.T("Documents.Review.Comparison"), parameters, new DialogOptions
        {
            FullWidth = true,
            MaxWidth = MaxWidth.Large,
            CloseButton = true
        });
    }

    private async Task OpenHistoryDialogAsync()
    {
        showHeaderToolsPanel = false;

        var entries = history.Select(entry => new ReviewHistoryDialogEntry
        {
            Lines = [..
                HistoryValues(entry)
                    .Select(value => $"{LanguageService.T($"Documents.Review.History.{value.Key}")}: {FormatHistoryValue(value.Key, value.Value)}")
            ]
        }).ToArray();

        var parameters = new DialogParameters<DocumentReviewHistoryDialog>
        {
            { x => x.Entries, entries }
        };

        await Dialogs.ShowAsync<DocumentReviewHistoryDialog>(LanguageService.T("Documents.Review.History"), parameters, new DialogOptions
        {
            FullWidth = true,
            MaxWidth = MaxWidth.Large,
            CloseButton = true
        });
    }

    private Task ConfirmFieldAsync() => SelectedField is { } field ? ConfirmFieldByIdAsync(field.Id) : Task.CompletedTask;

    private async Task ConfirmFieldByIdAsync(Guid fieldId)
    {
        if (!CanReview || Locked || busy) return;
        await MutateAsync(async () =>
        {
            await SaveDraftBeforeActionAsync();
            await SendAsync<object>($"api/Documents/{DocumentId}/extraction/confirm-fields", HttpMethod.Post,
                new ConfirmDocumentFieldsRequest { FieldIds = [fieldId], RowVersion = extraction!.RowVersion });
        }, false);
        if (hideConfirmedFields) SelectAdjacentVisibleField(fieldId);
    }

    private async Task SaveDraftBeforeActionAsync()
    {
        if (!dirty) return;
        await SendAsync<object>($"api/Documents/{DocumentId}/extraction", HttpMethod.Put, SaveBody());
        var updated = await SendAsync<ReadDocumentExtractionDto>($"api/Documents/{DocumentId}/extraction", HttpMethod.Get);
        if (updated is null || updated.ApprovalStatus != DocumentApprovalStatus.Pending)
            throw new InvalidOperationException();
        extraction!.RowVersion = updated.RowVersion;
    }

    private async Task MutateAsync(Func<Task> mutation, bool decision)
    {
        if (!CanReview || !HasLoadedDocument || Locked || busy || extraction is null || workspace is null) return;
        var decidedDocumentId = DocumentId;
        busy = true; errorMessage = null;
        try
        {
            var persisted = false;
            await workspace.ExecuteDecisionAsync(async () =>
            {
                await mutation();
                persisted = true;
            });
            // A busy workspace can return without invoking the decision delegate.
            if (!persisted) return;
            await LoadQueueAsync();

            if (decision && activeFacet == DocumentReviewFacet.Pending)
            {
                var nextPending = queue.FirstOrDefault(d => d.DocumentId != decidedDocumentId)?.DocumentId
                    ?? queue.FirstOrDefault()?.DocumentId;
                if (nextPending is { } id)
                    NavigateToDocument(id);
                else
                {
                    DocumentId = Guid.Empty;
                    ClearDocumentState();
                    NavigateToDocument(Guid.Empty);
                }
            }
            else
            {
                await LoadDocumentAsync();
                await LoadNeighboursAsync();
            }
        }
        catch (ReviewRequestException ex)
        {
            errorMessage = ErrorText(ex.Error);
            if (ex.Error.Status == (int)HttpStatusCode.Conflict)
            {
                if (await Dialogs.ShowMessageBoxAsync(LanguageService.T("Documents.Review.Conflict"),
                    LanguageService.T("Documents.Review.Conflict.ReloadPrompt"), yesText: LanguageService.T("Documents.Review.Reload"),
                    cancelText: LanguageService.T("Common.Cancel")) == true)
                    await LoadDocumentAsync();
            }
        }
        catch (Exception) when (!disposed) { errorMessage = LanguageService.T("Documents.Review.RequestFailed"); }
        finally { busy = false; if (!disposed) await InvokeAsync(StateHasChanged); }
    }

    private async Task<bool> ConfirmDiscardAsync()
    {
        if (!dirty) return true;
        if (await Dialogs.ShowMessageBoxAsync(LanguageService.T("Documents.Review.UnsavedChanges"),
            LanguageService.T("Documents.Review.DiscardPrompt"), yesText: LanguageService.T("Documents.Review.Discard"),
            cancelText: LanguageService.T("Common.Cancel")) != true) return false;
        dirty = false;
        return true;
    }
    private async Task NavigateAsync(ReviewNavigationDirection direction)
    {
        if (!CanReview || busy || loading || !await ConfirmDiscardAsync()) return;
        var target = direction == ReviewNavigationDirection.Next ? neighbours?.NextDocumentId : neighbours?.PreviousDocumentId;
        if (target is { } id) NavigateToDocument(id);
    }
    private Task SelectDocumentAsync(object? key)
    {
        // ReviewWorkspace has already confirmed this queue selection.
        if (CanReview && !busy && key is Guid id) { dirty = false; NavigateToDocument(id); }
        return Task.CompletedTask;
    }
    private async Task ChangeFacetAsync(object? key)
    {
        if (!CanReview || busy || key is not DocumentReviewFacet value) return;
        busy = true;
        StateHasChanged();
        try
        {
            dirty = false; activeFacet = value;
            loadedDocumentId = Guid.Empty;
            await LoadQueueAsync();
            var next = queue.FirstOrDefault()?.DocumentId ?? Guid.Empty;
            if (next == Guid.Empty) { DocumentId = Guid.Empty; ClearDocumentState(); }
            NavigateToDocument(next);
        }
        finally { busy = false; if (!disposed) StateHasChanged(); }
    }

    private static string? NormalizeReturnUrl(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
            return null;

        var trimmed = returnUrl.Trim();

        if (trimmed.Contains("://", StringComparison.Ordinal) || trimmed.StartsWith("//", StringComparison.Ordinal))
            return null;

        if (trimmed.StartsWith("/", StringComparison.Ordinal))
            return trimmed;

        return trimmed.StartsWith("crm/", StringComparison.OrdinalIgnoreCase) ? $"/{trimmed}" : null;
    }

    private void NavigateToDocument(Guid id)
    {
        WorkspaceContext.SetDocumentId(id == Guid.Empty ? null : id);
        Navigation.NavigateTo(
            $"/crm/documents/review{(id == Guid.Empty ? "" : $"/{id}")}?facet={activeFacet.ToString().ToLowerInvariant()}{(JobId is { } job ? $"&jobId={job}" : "")}{(normalizedReturnUrl is { } returnUrl ? $"&returnUrl={Uri.EscapeDataString(returnUrl)}" : "")}");
    }
    private async Task RefreshFromServerAsync()
    {
        if (!CanReview || busy || loading) return;
        busy = true;
        StateHasChanged();
        try
        {
            if (!await ConfirmDiscardAsync()) return;
            var requestedId = DocumentId;
            await LoadQueueAsync();
            if (requestedId != DocumentId) return;
            if (requestedId != Guid.Empty)
            {
                await LoadDocumentAsync();
                lastRemoteUpdateAt = DateTimeOffset.UtcNow;
            }
            if (hub is null) await ConnectHubAsync();
        }
        finally { busy = false; if (!disposed) StateHasChanged(); }
    }

    private async Task LoadSettingAsync()
    {
        try
        {
            var setting = await SendAsync<DocumentReviewUserSetting>("/api/UserSettingCqrs/GetByAppUserIdAndSettingName", HttpMethod.Get,
                query: new Dictionary<string, string?> { ["SettingName"] = SettingName });
            settingId = setting?.Id ?? Guid.Empty;
            if (bool.TryParse(setting?.SettingValue, out var value)) autoAdvance = value;
        }
        catch (Exception) when (!disposed) { errorMessage = LanguageService.T("Documents.Review.SettingsUnavailable"); }
    }
    private async Task SetAutoAdvanceAsync(bool value)
    {
        if (!CanReview || busy) return;
        try
        {
            var setting = new DocumentReviewUserSetting { Id = settingId, AppUserId = CurrentUser.GetAppUserIdOrEmpty(), SettingName = SettingName, SettingValue = value.ToString() };
            if (settingId == Guid.Empty)
            {
                var saved = await SendAsync<DocumentReviewUserSetting>("/api/UserSetting", HttpMethod.Post, setting) ?? throw new InvalidOperationException();
                settingId = saved.Id;
            }
            else await SendAsync<object>($"/api/UserSetting/{settingId}", HttpMethod.Put, setting);
            autoAdvance = value;
        }
        catch (Exception) when (!disposed) { errorMessage = LanguageService.T("Documents.Review.SettingsUnavailable"); }
    }

    private async Task ConnectHubAsync()
    {
        hubInitialized = true;
        try
        {
            hub = await SignalR.GetHubAsync("DocumentExtractionNotifications", lifetime.Token);
            hubHandlers.Add(hub.On<string>("ReceiveJobUpdate", _ => RefreshFromHubAsync()));
            hubHandlers.Add(hub.On<DocumentReviewOutcome>("DocumentReviewOutcome", outcome => RefreshFromHubAsync(outcome)));
            hubHandlers.Add(hub.On<DocumentReevaluationOutcome>("DocumentReevaluationOutcome", outcome => RefreshFromHubAsync(outcome)));
            hubHandlers.Add(hub.On<string>("JobCompleted", _ => RefreshFromHubAsync()));
            await hub.EnsureConnectedAsync(lifetime.Token);
        }
        catch (Exception) when (!disposed)
        {
            foreach (var handler in hubHandlers) handler.Dispose();
            hubHandlers.Clear();
            hub = null;
            errorMessage = LanguageService.T("Documents.Review.LiveUpdatesUnavailable");
            await InvokeAsync(StateHasChanged);
        }
    }
    private Task RefreshFromHubAsync(DocumentReviewOutcome? outcome = null) => InvokeAsync(async () =>
    {
        if (!CanReview || disposed || busy || loading) return;
        var requestedId = DocumentId;
        var hadDraft = dirty;
        busy = true;
        StateHasChanged();
        try
        {
            await LoadQueueAsync();
            if (hadDraft || dirty)
            {
                lastRemoteUpdateAt = DateTimeOffset.UtcNow;
                errorMessage = LanguageService.T("Documents.Review.DraftStaleRemoteUpdate");
            }
            else if (requestedId != Guid.Empty && requestedId == DocumentId)
            {
                await LoadDocumentAsync();
                lastRemoteUpdateAt = DateTimeOffset.UtcNow;
            }
            if (outcome is { Succeeded: false, ReasonCode: not null }) errorMessage = LanguageService.T(outcome.ReasonCode);
        }
        finally { busy = false; if (!disposed) StateHasChanged(); }
    });

    private Task RefreshFromHubAsync(DocumentReevaluationOutcome outcome) => RefreshFromHubAsync(new DocumentReviewOutcome
    {
        DocumentId = outcome.DocumentId,
        Succeeded = !outcome.Failed,
        ReasonCode = outcome.ReasonCode
    });

    private Task CaptureApiErrorAsync(ApiExceptionNotification notification)
    {
        if (notification.Endpoint.TrimStart('/') == requestEndpoint?.TrimStart('/')) requestError = notification.Error;
        return Task.CompletedTask;
    }
    private async Task<T?> SendAsync<T>(string endpoint, HttpMethod method, object? body = null, IReadOnlyDictionary<string, string?>? query = null)
    {
        await requestLock.WaitAsync(lifetime.Token);
        try
        {
            requestEndpoint = endpoint; requestError = null;
            // CQRS returns default for both empty 204 responses and notified API failures.
            var response = await Cqrs.SendAsync<T>(endpoint, method, body, query, lifetime.Token);
            if (requestError is { } error) throw new ReviewRequestException(error);
            return response;
        }
        finally { requestEndpoint = null; requestError = null; requestLock.Release(); }
    }

    /// <summary>Handles the modified save shortcut, which ReviewWorkspace deliberately excludes.</summary>
    [JSInvokable]
    public async Task SaveShortcutAsync()
    {
        if (CanReview && !Locked && !busy && dirty) await InvokeAsync(SaveAsync);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (disposed) return;
        disposed = true; lifetime.Cancel();
        LanguageService.OnChange -= RefreshLanguage;
        CurrentUser.OnChange -= UserChanged;
        ApiErrors.ExceptionCaptured -= CaptureApiErrorAsync;
        foreach (var handler in hubHandlers) handler.Dispose();
        if (hub is not null && subscribedJobId is { } job)
        {
            try { await hub.UnsubscribeAsync(job, null!, CancellationToken.None); }
            catch (Exception) { }
        }
        if (shortcutModule is not null)
        {
            try { await shortcutModule.InvokeVoidAsync("dispose"); await shortcutModule.DisposeAsync(); }
            catch (JSDisconnectedException) { }
        }
        shortcutReference?.Dispose();
        lifetime.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>Wraps an API error returned by a document review request.</summary>
    public sealed class ReviewRequestException(ApiErrorResponse error) : Exception
    {
        /// <summary>Structured backend failure captured before the CQRS provider returns its default value.</summary>
        public ApiErrorResponse Error { get; } = error;
    }
}
