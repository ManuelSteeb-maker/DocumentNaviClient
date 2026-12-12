using Microsoft.AspNetCore.Components;
using MudBlazor;
using Razor.Cqrs;
using Razor.Grid;
using Razor.Http;
using System.Net;
using DocumentNavi.Models.Crm;

namespace DocumentNavi.Components.Pages.Crm.DocumentAi;

/// <summary>Optional external accounting handoff workflow with explicit manual selection and non-authoritative CRM boundaries.</summary>
public partial class DocumentAccountingHandoff : IDisposable
{
    private bool searching;
    private bool submitting;
    private bool hasAccountingHandoffPermission = true;
    private bool executionConfirmed;
    private string? searchText;
    private string? searchError;
    private string? errorMessage;
    private string? handoffComment;
    private string? reconcileExternalReference;
    private string? requestEndpoint;
    private ApiErrorResponse? requestError;
    private readonly SemaphoreSlim requestLock = new(1, 1);
    private readonly HashSet<Guid> selectedRelationshipIds = [];
    private readonly Dictionary<Guid, string> idempotencyKeys = [];
    private List<AccountingHandoffCandidate> candidates = [];

    private sealed class AccountingHandoffCandidate
    {
        public Guid DocumentId { get; init; }
        public string DocumentTitle { get; init; } = string.Empty;
        public DocumentReview.ReadDocumentRelationshipDto Relationship { get; set; } = new();
    }

    private sealed class SubmitAccountingHandoffRequest
    {
        public Guid RowVersion { get; set; }
        public string IdempotencyKey { get; set; } = string.Empty;
        public string? Comment { get; set; }
    }

    private sealed class ReconcileAccountingHandoffRequest
    {
        public Guid RowVersion { get; set; }
        public string ExternalAccountingReference { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? FailureCode { get; set; }
        public string? Comment { get; set; }
    }

    [Inject]
    private ICqrsDataProvider CqrsDataProvider { get; set; } = default!;

    [Inject]
    private IApiExceptionNotifier ApiErrors { get; set; } = default!;

    private bool CanAccessWorkflow { get; set; } 
    private bool HasAccountingHandoffPermission => CanAccessWorkflow && hasAccountingHandoffPermission;
    private bool CanSearch => HasAccountingHandoffPermission && !searching && !string.IsNullOrWhiteSpace(searchText);

    private IReadOnlyList<AccountingHandoffCandidate> SelectedCandidates =>
        [.. candidates.Where(c => selectedRelationshipIds.Contains(c.Relationship.Id))];

    private int SelectedCount => SelectedCandidates.Count;
    private int SelectedSubmitCount => SelectedCandidates.Count(c => c.Relationship.Status == DocumentReview.DocumentRelationshipStatus.Confirmed && c.Relationship.RowVersion != Guid.Empty);
    private int SelectedRetryCount => SelectedCandidates.Count(c => c.Relationship.Status == DocumentReview.DocumentRelationshipStatus.HandoffFailed && c.Relationship.RowVersion != Guid.Empty);
    private int SelectedReconcileCount => SelectedCandidates.Count(c => c.Relationship.Status is DocumentReview.DocumentRelationshipStatus.HandoffPending or DocumentReview.DocumentRelationshipStatus.HandoffDelivered && c.Relationship.RowVersion != Guid.Empty);

    private bool CanSubmitSelected => HasAccountingHandoffPermission && executionConfirmed && !submitting && SelectedSubmitCount > 0;

    private bool CanRetrySelected => HasAccountingHandoffPermission && executionConfirmed && !submitting && SelectedRetryCount > 0;

    private bool CanReconcileAcceptedSelected => HasAccountingHandoffPermission && executionConfirmed && !submitting && !string.IsNullOrWhiteSpace(reconcileExternalReference)
        && SelectedReconcileCount > 0;

    private bool CanReconcileRejectedSelected => HasAccountingHandoffPermission && executionConfirmed && !submitting && !string.IsNullOrWhiteSpace(reconcileExternalReference)
        && SelectedReconcileCount > 0;

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        CanAccessWorkflow = CurrentUser.IsAuthenticated && await CurrentUser.IsInRole("admin");
        await base.OnInitializedAsync();
        ApiErrors.ExceptionCaptured += CaptureApiErrorAsync;
        try
        {
            //hasAccountingHandoffPermission = await CurrentUser.HasPermission("accounting-handoff");
        }
        catch
        {
            //hasAccountingHandoffPermission = false;
        }
    }

    private Task OnSearchChanged(string? value)
    {
        searchText = value;
        searchError = null;
        return Task.CompletedTask;
    }

    private async Task SearchAsync()
    {
        if (!CanSearch)
            return;

        searching = true;
        errorMessage = null;
        searchError = null;
        executionConfirmed = false;
        selectedRelationshipIds.Clear();
        candidates = [];

        try
        {
            var query = new Dictionary<string, string?>
            {
                ["globalFilter"] = searchText?.Trim(),
                ["approvalStatus"] = DocumentApprovalStatus.Approved.ToString()
            };

            var page = await SendAsync<GridResponse<DocumentMetadata>>(
                "api/Documents",
                HttpMethod.Get,
                query: query);

            var documents = page?.Items ?? [];
            var loadedCandidates = new List<AccountingHandoffCandidate>();

            foreach (var document in documents.Take(25))
            {
                var relationships = await SendAsync<List<DocumentReview.ReadDocumentRelationshipDto>>(
                    $"api/DocumentRelationships/endpoint/{(int)DocumentReview.DocumentRelationshipEndpointKind.Document}/{document.Id}",
                    HttpMethod.Get) ?? [];

                foreach (var relationship in relationships.Where(IsAccountingRelationship))
                {
                    loadedCandidates.Add(new AccountingHandoffCandidate
                    {
                        DocumentId = document.Id,
                        DocumentTitle = string.IsNullOrWhiteSpace(document.Title) ? document.OriginalFileName : document.Title,
                        Relationship = relationship
                    });

                    if (!string.IsNullOrWhiteSpace(relationship.IdempotencyKey) && !idempotencyKeys.ContainsKey(relationship.Id))
                        idempotencyKeys[relationship.Id] = relationship.IdempotencyKey;
                }
            }

            candidates = loadedCandidates
                .OrderBy(c => c.DocumentTitle, StringComparer.OrdinalIgnoreCase)
                .ThenBy(c => c.Relationship.Id)
                .ToList();

            if (candidates.Count == 0)
                searchError = LanguageService.T("Documents.OptionalWorkflow.AccountingHandoff.Unavailable");
        }
        catch (AccountingRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.Forbidden)
        {
            //hasAccountingHandoffPermission = false;
            errorMessage = LanguageService.T("Documents.OptionalWorkflow.AccountingHandoff.PermissionMissing");
        }
        catch (AccountingRequestException)
        {
            searchError = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            searching = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private bool IsSelected(Guid relationshipId) => selectedRelationshipIds.Contains(relationshipId);

    private void ToggleSelection(Guid relationshipId, bool selected)
    {
        executionConfirmed = false;
        if (selected)
            selectedRelationshipIds.Add(relationshipId);
        else
            selectedRelationshipIds.Remove(relationshipId);
    }

    private void ConfirmExecutionChanged(bool value) => executionConfirmed = value;

    private void ClearSelectionQueue()
    {
        executionConfirmed = false;
        selectedRelationshipIds.Clear();
    }

    private async Task SubmitSelectedAsync()
    {
        if (!CanSubmitSelected)
            return;

        await ProcessSelectedAsync(
            c => c.Relationship.Status == DocumentReview.DocumentRelationshipStatus.Confirmed,
            SubmitAccountingHandoffAsync);
    }

    private async Task RetrySelectedAsync()
    {
        if (!CanRetrySelected)
            return;

        await ProcessSelectedAsync(
            c => c.Relationship.Status == DocumentReview.DocumentRelationshipStatus.HandoffFailed,
            SubmitAccountingHandoffAsync);
    }

    private async Task ReconcileAcceptedSelectedAsync()
    {
        if (!CanReconcileAcceptedSelected)
            return;

        await ProcessSelectedAsync(
            c => c.Relationship.Status is DocumentReview.DocumentRelationshipStatus.HandoffPending or DocumentReview.DocumentRelationshipStatus.HandoffDelivered,
            c => ReconcileAccountingHandoffAsync(c, "Accepted"));
    }

    private async Task ReconcileRejectedSelectedAsync()
    {
        if (!CanReconcileRejectedSelected)
            return;

        await ProcessSelectedAsync(
            c => c.Relationship.Status is DocumentReview.DocumentRelationshipStatus.HandoffPending or DocumentReview.DocumentRelationshipStatus.HandoffDelivered,
            c => ReconcileAccountingHandoffAsync(c, "Rejected"));
    }

    private async Task ProcessSelectedAsync(
        Func<AccountingHandoffCandidate, bool> predicate,
        Func<AccountingHandoffCandidate, Task> action)
    {
        if (!HasAccountingHandoffPermission)
            return;

        var selected = SelectedCandidates.Where(predicate).ToList();
        if (selected.Count == 0)
            return;

        submitting = true;
        errorMessage = null;

        try
        {
            foreach (var candidate in selected)
                await action(candidate);
        }
        catch (AccountingRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.Forbidden)
        {
            //hasAccountingHandoffPermission = false;
            errorMessage = LanguageService.T("Documents.OptionalWorkflow.AccountingHandoff.PermissionMissing");
        }
        catch (AccountingRequestException)
        {
            errorMessage = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            submitting = false;
            if (errorMessage is null)
            {
                selectedRelationshipIds.Clear();
                executionConfirmed = false;
            }
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task SubmitAccountingHandoffAsync(AccountingHandoffCandidate candidate)
    {
        if (candidate.Relationship.RowVersion == Guid.Empty)
            return;

        var idempotencyKey = GetOrCreateIdempotencyKey(candidate.Relationship.Id, candidate.Relationship.IdempotencyKey);

        try
        {
            var updated = await SendAsync<DocumentReview.ReadDocumentRelationshipDto>(
                $"api/DocumentRelationships/{candidate.Relationship.Id}/accounting-handoff",
                HttpMethod.Post,
                new SubmitAccountingHandoffRequest
                {
                    RowVersion = candidate.Relationship.RowVersion,
                    IdempotencyKey = idempotencyKey,
                    Comment = handoffComment
                });

            if (updated is null)
            {
                await ReloadRelationshipAsync(candidate.Relationship.Id);
                return;
            }

            UpsertRelationship(candidate.Relationship.Id, updated);
        }
        catch (AccountingRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.Conflict)
        {
            var latest = await ReloadRelationshipAsync(candidate.Relationship.Id);
            if (latest is null || latest.RowVersion == Guid.Empty)
                return;

            var retry = await SendAsync<DocumentReview.ReadDocumentRelationshipDto>(
                $"api/DocumentRelationships/{candidate.Relationship.Id}/accounting-handoff",
                HttpMethod.Post,
                new SubmitAccountingHandoffRequest
                {
                    RowVersion = latest.RowVersion,
                    IdempotencyKey = idempotencyKey,
                    Comment = handoffComment
                });

            if (retry is not null)
                UpsertRelationship(candidate.Relationship.Id, retry);
        }
    }

    private async Task ReconcileAccountingHandoffAsync(AccountingHandoffCandidate candidate, string status)
    {
        if (candidate.Relationship.RowVersion == Guid.Empty || string.IsNullOrWhiteSpace(reconcileExternalReference))
            return;

        try
        {
            var updated = await SendAsync<DocumentReview.ReadDocumentRelationshipDto>(
                $"api/DocumentRelationships/{candidate.Relationship.Id}/accounting-handoff/reconcile",
                HttpMethod.Put,
                new ReconcileAccountingHandoffRequest
                {
                    RowVersion = candidate.Relationship.RowVersion,
                    ExternalAccountingReference = reconcileExternalReference.Trim(),
                    Status = status,
                    FailureCode = status == "Rejected" ? candidate.Relationship.AccountingFailureCode ?? "external_rejected" : null,
                    Comment = handoffComment
                });

            if (updated is null)
            {
                await ReloadRelationshipAsync(candidate.Relationship.Id);
                return;
            }

            UpsertRelationship(candidate.Relationship.Id, updated);
        }
        catch (AccountingRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.Conflict)
        {
            await ReloadRelationshipAsync(candidate.Relationship.Id);
        }
    }

    private async Task<DocumentReview.ReadDocumentRelationshipDto?> ReloadRelationshipAsync(Guid relationshipId)
    {
        var latest = await SendAsync<DocumentReview.ReadDocumentRelationshipDto>(
            $"api/DocumentRelationships/{relationshipId}",
            HttpMethod.Get);

        if (latest is null)
            return null;

        UpsertRelationship(relationshipId, latest);
        return latest;
    }

    private void UpsertRelationship(Guid relationshipId, DocumentReview.ReadDocumentRelationshipDto relationship)
    {
        var existing = candidates.FirstOrDefault(c => c.Relationship.Id == relationshipId);
        if (existing is null)
            return;

        if (!IsAccountingRelationship(relationship))
        {
            selectedRelationshipIds.Remove(relationshipId);
            candidates = [.. candidates.Where(c => c.Relationship.Id != relationshipId)];
            return;
        }

        existing.Relationship = relationship;
        if (!string.IsNullOrWhiteSpace(relationship.IdempotencyKey))
            idempotencyKeys[relationshipId] = relationship.IdempotencyKey;
    }

    private string GetOrCreateIdempotencyKey(Guid relationshipId, string? existingKey)
    {
        if (!string.IsNullOrWhiteSpace(existingKey))
        {
            idempotencyKeys[relationshipId] = existingKey;
            return existingKey;
        }

        if (idempotencyKeys.TryGetValue(relationshipId, out var cached) && !string.IsNullOrWhiteSpace(cached))
            return cached;

        var generated = Guid.NewGuid().ToString("N");
        idempotencyKeys[relationshipId] = generated;
        return generated;
    }

    private static bool IsAccountingRelationship(DocumentReview.ReadDocumentRelationshipDto relationship) =>
        relationship.Kind == DocumentReview.DocumentRelationshipKind.Settles
        && relationship.Status != DocumentReview.DocumentRelationshipStatus.Proposed
        && relationship.Status != DocumentReview.DocumentRelationshipStatus.Rejected;

    private static Color AccountingStatusColor(DocumentReview.DocumentRelationshipStatus status) => status switch
    {
        DocumentReview.DocumentRelationshipStatus.HandoffReconciled => Color.Success,
        DocumentReview.DocumentRelationshipStatus.HandoffDelivered => Color.Info,
        DocumentReview.DocumentRelationshipStatus.HandoffPending => Color.Warning,
        DocumentReview.DocumentRelationshipStatus.HandoffFailed => Color.Error,
        DocumentReview.DocumentRelationshipStatus.Confirmed => Color.Primary,
        _ => Color.Default
    };

    private string RelationshipStatusText(DocumentReview.DocumentRelationshipStatus status) =>
        LanguageService.T($"Documents.Relationships.Status.{status}");

    private string RelationshipKindText(DocumentReview.DocumentRelationshipKind kind) =>
        LanguageService.T($"Documents.Relationships.Kind.{kind}");

    private static string FormatAccountingTimestamp(DateTimeOffset? value) =>
        value?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "-";

    private Task CaptureApiErrorAsync(ApiExceptionNotification notification)
    {
        if (notification.Endpoint.TrimStart('/') == requestEndpoint?.TrimStart('/'))
            requestError = notification.Error;

        return Task.CompletedTask;
    }

    private async Task<T?> SendAsync<T>(string endpoint, HttpMethod method, object? body = null, IReadOnlyDictionary<string, string?>? query = null)
    {
        await requestLock.WaitAsync(CancellationToken.None);
        try
        {
            requestEndpoint = endpoint;
            requestError = null;
            var response = await CqrsDataProvider.SendAsync<T>(endpoint, method, body, query, CancellationToken.None);
            if (requestError is { } error)
                throw new AccountingRequestException(error);

            return response;
        }
        finally
        {
            requestEndpoint = null;
            requestError = null;
            requestLock.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        ApiErrors.ExceptionCaptured -= CaptureApiErrorAsync;
        requestLock.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>Wraps API failures raised during accounting handoff requests.</summary>
    public sealed class AccountingRequestException(ApiErrorResponse error) : Exception
    {
        /// <summary>Structured backend error payload.</summary>
        public ApiErrorResponse Error { get; } = error;
    }
}
