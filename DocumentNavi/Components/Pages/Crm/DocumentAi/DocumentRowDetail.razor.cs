using Microsoft.AspNetCore.Components;
using Razor.Components.Indicators;
using Razor.Components.JobUpdates;
using Razor.Cqrs;
using Razor.Http;
using DocumentNavi.Models.Crm;

namespace DocumentNavi.Components.Pages.Crm.DocumentAi;

/// <summary>On-demand processing summary and review entry point for one persisted document.</summary>
public partial class DocumentRowDetail
{
    /// <summary>Persisted row whose metadata is updated in place on live notifications.</summary>
    [Parameter, EditorRequired]
    public DocumentMetadata Document { get; set; } = default!;
    /// <summary>Parent scan notification version; changes reload only expanded details.</summary>
    [Parameter]
    public int RefreshVersion { get; set; }
    /// <summary>Authenticated framework download action supplied by the page.</summary>
    [Parameter]
    public EventCallback<DocumentMetadata> OnDownload { get; set; }

    /// <summary>Optional context path to restore when leaving review back to documents.</summary>
    [Parameter]
    public string? ReviewReturnUrl { get; set; }

    /// <summary>Requests rerendering of the updated grid row without resetting expansion.</summary>
    [Parameter]
    public EventCallback OnRowChanged { get; set; }

    [Inject]
    private ICqrsDataProvider Cqrs { get; set; } = default!;
    [Inject]
    private IApiExceptionNotifier ApiErrors { get; set; } = default!;
    private Guid loadedId;
    private int loadedVersion = -1;
    private CancellationTokenSource? loadCancellation;
    private readonly CancellationTokenSource lifetime = new();
    private bool disposed;
    private bool loading;
    private bool scanStarting;
    private bool scanActive;
    private int minimumAttempt;
    private bool scanTerminal;
    private bool reviewOpen;
    private string? errorKey;
    private Guid? jobId;
    private Guid? scanSubmissionId;
    private DateTimeOffset? lastScanStateUpdatedUtc;
    private int? lastScanProgressPercent;
    private string? requestEndpoint;
    private ApiErrorResponse? requestError;
    private ReadDocumentExtractionDto? extraction;
    private IReadOnlyList<ReadDocumentProcessingStepDto> records = [];
    private IReadOnlyList<PipelineStep> steps = [];
    private bool hasOptionalWorkflowProposal;
    private string? latestSafeErrorCode;
    private string? latestSafeErrorMessage;
    private bool CanShowExtraction => extraction is not null && !scanStarting && !loading
        && steps.FirstOrDefault(s => s.Key == "Analysis")?.State is PipelineStepState.Succeeded or PipelineStepState.Warning;
    private bool CanOpenOptionalWorkflow => hasOptionalWorkflowProposal;
    private bool HasCancelCapability => false;
    private string RecoveryAvailabilityReasonKey => "Documents.Workspace.CapabilityUnavailable";
    private string? SafeDiagnostics => string.IsNullOrWhiteSpace(latestSafeErrorCode)
        ? null
        : latestSafeErrorCode;

    private string BuildReviewHref()
    {
        var baseHref = $"/crm/documents/review/{Document.Id}?facet=pending";
        return string.IsNullOrWhiteSpace(ReviewReturnUrl)
            ? baseHref
            : $"{baseHref}&returnUrl={Uri.EscapeDataString(ReviewReturnUrl)}";
    }

    private string BuildOptionalWorkflowHref() => $"/crm/documents/optional-workflow/{Document.Id}";
    private string BuildCasesRelationshipsHref() => $"/crm/documents/cases-relationships/{Document.Id}";

    private async Task<bool> ResolveOptionalWorkflowProposalAsync(Guid documentId)
    {
        try
        {
            var accepted = await GetSafelyAsync<ReadDocumentExtractionDto>($"api/Documents/{documentId}/extraction?target=Accepted", lifetime.Token);
            if (accepted is null || !accepted.IsAccepted || accepted.ApprovalStatus != DocumentApprovalStatus.Approved)
                return false;
        }
        catch
        {
            return false;
        }

        try
        {
            var matches = await GetSafelyAsync<ReadDocumentPartyMatchesResultDto>($"api/DocumentParties/document/{documentId}", lifetime.Token);
            if (matches?.Matches.Count > 0)
                return true;
        }
        catch
        {
        }

        try
        {
            var candidates = await GetSafelyAsync<List<ReadDocumentInvoiceCandidateDto>>($"api/DocumentInvoiceCandidates/document/{documentId}", lifetime.Token);
            if (candidates?.Count > 0)
                return true;
        }
        catch
        {
        }

        return false;
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        LanguageService.OnChange += RefreshLanguage;
        ApiErrors.ExceptionCaptured += CaptureApiErrorAsync;
    }

    private void RefreshLanguage() => _ = InvokeAsync(() =>
    {
        if (disposed)
            return;
        steps = DocumentPipeline.BuildSteps(records, extraction, key => LanguageService.T(key), scanStarting);
        StateHasChanged();
    });

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (loadedId == Document.Id && loadedVersion == RefreshVersion)
        {
            steps = DocumentPipeline.BuildSteps(records, extraction, key => LanguageService.T(key), scanStarting);
            return;
        }
        if (loadedId != Document.Id)
        {
            records = [];
            extraction = null;
            minimumAttempt = 0;
            jobId = null;
            scanSubmissionId = null;
            lastScanStateUpdatedUtc = null;
            lastScanProgressPercent = null;
            scanStarting = false;
            scanActive = false;
            reviewOpen = false;
        }
        loadedId = Document.Id;
        loadedVersion = RefreshVersion;
        steps = DocumentPipeline.BuildSteps(records, extraction, key => LanguageService.T(key), scanStarting);
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        loadCancellation?.Cancel();
        loadCancellation?.Dispose();
        var request = loadCancellation = new CancellationTokenSource();
        var id = Document.Id;
        loading = true;
        errorKey = null;
        List<ReadDocumentProcessingStepDto>? stages = null;
        try
        {
            var metadata = await GetSafelyAsync<DocumentMetadata>($"api/Documents/{id}", request.Token);
            stages = await GetSafelyAsync<List<ReadDocumentProcessingStepDto>>($"api/Documents/{id}/processing-steps", request.Token);
            var detail = await GetSafelyAsync<ReadDocumentExtractionDto>($"api/Documents/{id}/extraction?includeSteps=true", request.Token);
            var modelId = detail?.PrebuiltDocumentModelId ??
                (Guid.TryParse(detail?.ModelId, out var parsedModelId) ? parsedModelId : (Guid?)null);
            if (detail is { FieldDefinitions.Count: 0 } && modelId is { } scopedModelId)
                detail.FieldDefinitions = await GetSafelyAsync<List<ReadDocumentFieldDefinitionDto>>(
                    $"api/PrebuiltDocumentModel/{scopedModelId}/fields", request.Token) ?? [];
            if (disposed || request.IsCancellationRequested || id != Document.Id)
                return;
            if (metadata is not null)
            {
                Document.ProcessingStatus = metadata.ProcessingStatus;
                Document.LastFailedStep = metadata.LastFailedStep;
                Document.PipelineState = metadata.PipelineState;
                Document.CategoryName = metadata.CategoryName;
                Document.ClassificationConfidence = metadata.ClassificationConfidence;
                Document.ApprovalStatus = metadata.ApprovalStatus;
            }
            records = stages ?? detail?.ProcessingSteps ?? [];
            records = records.Where(s => s.Attempt >= minimumAttempt).ToArray();
            hasOptionalWorkflowProposal = await ResolveOptionalWorkflowProposalAsync(id);
            var latestFailure = records.Where(s => s.State == DocumentProcessingStepState.Failed)
                .OrderByDescending(s => s.Attempt)
                .ThenByDescending(s => s.StartedAt)
                .FirstOrDefault();
            latestSafeErrorCode = latestFailure?.ErrorCode;
            latestSafeErrorMessage = latestFailure?.ErrorMessage;
            var latest = records.Count == 0 ? [] : records.Where(s => s.Attempt == records.Max(x => x.Attempt)).ToArray();
            if (scanActive && !latest.Any(s => s.State == DocumentProcessingStepState.Running) &&
                (metadata?.ProcessingStatus == DocumentProcessingStatus.Completed &&
                    latest.Any(s => s.Step == DocumentProcessingStep.Analysis &&
                        s.State is DocumentProcessingStepState.Succeeded or DocumentProcessingStepState.Warning or DocumentProcessingStepState.Skipped) ||
                 metadata?.ProcessingStatus == DocumentProcessingStatus.Failed &&
                    latest.Any(s => s.State == DocumentProcessingStepState.Failed)))
            {
                scanActive = false;
                scanTerminal = true;
            }
            extraction = detail;
            var analysisStart = records.Where(s => s.Step == DocumentProcessingStep.Analysis)
                .OrderByDescending(s => s.Attempt).ThenByDescending(s => s.StartedAt).FirstOrDefault()?.StartedAt;
            if (extraction is not null && extraction.ExtractedAt != default && analysisStart is { } started &&
                DateTime.SpecifyKind(extraction.ExtractedAt, DateTimeKind.Utc) < started.UtcDateTime)
                extraction = null;
            steps = DocumentPipeline.BuildSteps(records, extraction, key => LanguageService.T(key), scanStarting);
            await OnRowChanged.InvokeAsync();
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception)
        {
            if (!disposed && !request.IsCancellationRequested)
            {
                errorKey = "Documents.Pipeline.LoadError";
                extraction = null;
                records = stages?.Where(s => s.Attempt >= minimumAttempt).ToArray() ?? [];
                steps = DocumentPipeline.BuildSteps(records, null, key => LanguageService.T(key), scanStarting);
            }
        }
        finally
        {
            if (!disposed && ReferenceEquals(request, loadCancellation))
                loading = false;
        }
    }

    private Task CaptureApiErrorAsync(ApiExceptionNotification notification)
    {
        if (notification.Endpoint.TrimStart('/') == requestEndpoint?.TrimStart('/'))
            requestError = notification.Error;
        return Task.CompletedTask;
    }

    private async Task<T?> GetSafelyAsync<T>(string endpoint, CancellationToken token)
    {
        try
        {
            requestEndpoint = endpoint;
            requestError = null;
            var result = await Cqrs.SendAsync<T>(endpoint, HttpMethod.Get, cancellationToken: token);
            if (requestError?.Status == (int)System.Net.HttpStatusCode.NotFound)
            {
                await Task.Delay(500, token);
                requestError = null;
                result = await Cqrs.SendAsync<T>(endpoint, HttpMethod.Get, cancellationToken: token);
            }
            return result;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception)
        {
            if (!disposed && !token.IsCancellationRequested)
                errorKey = "Documents.Pipeline.LoadError";
            return default;
        }
        finally
        {
            requestEndpoint = null;
            requestError = null;
        }
    }

    private void ToggleReview() => reviewOpen = !reviewOpen;

    private async Task RescanAsync()
    {
        if (scanStarting || scanActive || disposed)
            return;
        var previousMinimumAttempt = minimumAttempt;
        var previousRecords = records;
        var previousExtraction = extraction;
        scanStarting = true;
        scanActive = true;
        scanTerminal = false;
        lastScanStateUpdatedUtc = null;
        lastScanProgressPercent = null;
        minimumAttempt = records.Count == 0 ? 0 : records.Max(s => s.Attempt) + 1;
        reviewOpen = false;
        errorKey = null;
        jobId = Guid.NewGuid();
        var requestedJobId = jobId.Value;
        scanSubmissionId = requestedJobId;
        var documentId = Document.Id;
        steps = DocumentPipeline.BuildSteps([], null, key => LanguageService.T(key), true);
        await InvokeAsync(StateHasChanged);
        await Task.Yield();
        try
        {
            var response = await Cqrs.SendAsync<ScanDocumentsResponse>("api/Documents/scan", HttpMethod.Post,
                body: new { JobId = requestedJobId, DocumentIds = new[] { documentId } }, cancellationToken: lifetime.Token);
            if (disposed || Document.Id != documentId || scanSubmissionId != requestedJobId)
                return;
            if (response?.ScanJobId is { } acceptedId)
                jobId = acceptedId;
            if (!scanTerminal)
                Document.ProcessingStatus = DocumentProcessingStatus.Processing;
            scanStarting = false;
            await LoadAsync();
        }
        catch (Exception)
        {
            if (!disposed && Document.Id == documentId && scanSubmissionId == requestedJobId)
            {
                minimumAttempt = previousMinimumAttempt;
                records = previousRecords;
                extraction = previousExtraction;
                errorKey = "Documents.Pipeline.ScanError";
                scanActive = false;
                jobId = null;
                steps = DocumentPipeline.BuildSteps(records, extraction, key => LanguageService.T(key));
            }
        }
        finally
        {
            if (!disposed && Document.Id == documentId && scanSubmissionId == requestedJobId)
            {
                scanStarting = false;
                scanSubmissionId = null;
            }
        }
    }

    private async Task OnScanStateChangedAsync(JobUpdateState state)
    {
        if (disposed || jobId is null || state.JobKey != jobId.Value.ToString() || state.LastUpdatedUtc is null)
            return;

        var eventTimestamp = state.LastUpdatedUtc.Value.ToUniversalTime();
        if (lastScanStateUpdatedUtc is { } last && eventTimestamp < last)
            return;

        if (!state.IsCompleted && !state.IsFailed && lastScanProgressPercent is { } previousProgress && state.ProgressPercent < previousProgress)
            return;

        lastScanStateUpdatedUtc = eventTimestamp;
        lastScanProgressPercent = state.ProgressPercent;

        if (state.IsCompleted || state.IsFailed)
        {
            scanTerminal = true;
            scanActive = false;
            scanStarting = false;
        }

        await LoadAsync();

        if (state.IsFailed)
            errorKey = "Documents.Pipeline.ScanError";
    }

    private void ShowCancelUnavailable()
    {
        errorKey = RecoveryAvailabilityReasonKey;
    }

    /// <summary>Cancels obsolete requests and lets the framework panel dispose its hub subscription.</summary>
    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        LanguageService.OnChange -= RefreshLanguage;
        ApiErrors.ExceptionCaptured -= CaptureApiErrorAsync;
        loadCancellation?.Cancel();
        loadCancellation?.Dispose();
        lifetime.Cancel();
        lifetime.Dispose();
        GC.SuppressFinalize(this);
    }
}
