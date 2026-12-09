using DocumentNavi.Services.Documents;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Razor.Cqrs;
using Razor.Grid;
using DocumentNavi.Models.Crm;

namespace DocumentNavi.Components.Pages.Crm.DocumentAi;

/// <summary>Optional downstream cases and relationships workflow separated from extraction review.</summary>
public partial class DocumentCasesRelationships
{
    private bool loading;
    private bool searching;
    private bool busy;
    private bool isSubmitting;
    private bool paymentsLoading;
    private bool paymentBusy;
    private bool allocationsLoading;
    private string? searchText;
    private string? searchError;
    private string? errorMessage;
    private string? paymentsError;
    private string? allocationsError;
    private string? relationshipComment;
    private string? recordComment;
    private string? allocationReviewComment;
    private IReadOnlyList<SearchResult> searchResults = [];
    private IReadOnlyList<DocumentReview.ReadDocumentRelationshipDto> relationships = [];
    private IReadOnlyList<DocumentReview.ReadDocumentRelatedRecordDto> records = [];
    private IReadOnlyList<ReadDocumentPaymentDto> documentPayments = [];
    private IReadOnlyList<ReadDocumentInvoiceAllocationDto> paymentAllocations = [];
    private readonly CreateDocumentPaymentDto paymentCreate = new();
    private readonly ProposeDocumentInvoiceAllocationDto allocationProposal = new();
    private Guid paymentLookupId;
    private Guid? selectedPaymentId;
    private Guid? selectedAllocationId;
    private IReadOnlyList<string> timeline = [];

    private sealed class SearchResult
    {
        public Guid DocumentId { get; init; }
        public string Title { get; init; } = string.Empty;
    }

    /// <summary>
    /// Gets or sets the document identifier.
    /// </summary>
    [Parameter]
    public Guid DocumentId { get; set; }

    [Inject]
    private ICqrsDataProvider CqrsDataProvider { get; set; } = default!;

    [Inject]
    private DocumentWorkspaceContextState WorkspaceContext { get; set; } = default!;

    private Guid loadedDocumentId;

    private bool CanAccessWorkflow { get; set; }
    private bool hasSelection => DocumentId != Guid.Empty;
    private bool CanSearch => CanAccessWorkflow && !searching && !string.IsNullOrWhiteSpace(searchText);
    private ReadDocumentPaymentDto? CurrentPayment => selectedPaymentId is { } id
        ? documentPayments.FirstOrDefault(p => p.Id == id)
        : documentPayments.FirstOrDefault();
    private ReadDocumentInvoiceAllocationDto? CurrentAllocation => selectedAllocationId is { } id
        ? paymentAllocations.FirstOrDefault(a => a.Id == id)
        : paymentAllocations.FirstOrDefault();
    private bool CanManagePayments => CanAccessWorkflow && hasSelection;
    private bool CanCreatePayment => CanManagePayments
        && !paymentBusy
        && paymentCreate.BookingDate is not null
        && paymentCreate.Amount is { } paymentAmount
        && paymentAmount > 0
        && !string.IsNullOrWhiteSpace(paymentCreate.Currency);
    private bool CanLoadPayment => CanManagePayments && !paymentBusy && paymentLookupId != Guid.Empty;
    private bool CanLoadPaymentAllocations => CanManagePayments && !paymentBusy && CurrentPayment is not null;
    private bool CanProposeAllocation => CanManagePayments && !paymentBusy && CurrentPayment is not null
        && allocationProposal.InvoiceCandidateId != Guid.Empty && allocationProposal.Amount is > 0;
    private bool CanReviewAllocation => CanManagePayments && !paymentBusy && CurrentAllocation is not null && CurrentAllocation.RowVersion != Guid.Empty;
    private bool CurrentAllocationBlocksConfirmation => CurrentAllocation?.IsCurrencyMismatch == true
        || CurrentAllocation?.IsOverpayment == true
        || HasReasonCode(CurrentAllocation?.ReasonCodes, "currency_mismatch", "overpayment");
    private bool CanConfirmAllocation => CanReviewAllocation && !CurrentAllocationBlocksConfirmation;
    private bool CanRejectAllocation => CanReviewAllocation;

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        CanAccessWorkflow = CurrentUser.IsAuthenticated && await CurrentUser.IsInRole("admin");
        await base.OnInitializedAsync();
    }

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (DocumentId == Guid.Empty && WorkspaceContext.DocumentId is { } contextDocumentId)
            DocumentId = contextDocumentId;

        if (loadedDocumentId == DocumentId)
            return;

        loadedDocumentId = DocumentId;
        WorkspaceContext.SetDocumentId(DocumentId == Guid.Empty ? null : DocumentId);
        await LoadDocumentContextAsync();
    }

    private Task OnSearchTextChanged(string? value)
    {
        searchText = value;
        searchError = null;
        if (string.IsNullOrWhiteSpace(value)) searchResults = [];
        return Task.CompletedTask;
    }

    private async Task SearchDocumentsAsync()
    {
        if (!CanSearch)
            return;

        searching = true;
        searchError = null;
        searchResults = [];

        try
        {
            var query = new Dictionary<string, string?>
            {
                ["globalFilter"] = searchText?.Trim(),
                ["approvalStatus"] = DocumentApprovalStatus.Approved.ToString()
            };

            var page = await CqrsDataProvider.SendAsync<GridResponse<DocumentMetadata>>(
                "api/Documents",
                HttpMethod.Get,
                queryParameters: query,
                cancellationToken: CancellationToken.None);

            var items = page?.Items ?? [];
            searchResults = [.. items.Select(i => new SearchResult
            {
                DocumentId = i.Id,
                Title = string.IsNullOrWhiteSpace(i.Title) ? i.OriginalFileName : i.Title
            })];

            if (searchResults.Count == 0)
                searchError = LanguageService.T("Documents.Relationships.RelationshipsEmpty");
        }
        catch
        {
            searchError = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            searching = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task SelectDocumentAsync(Guid documentId)
    {
        DocumentId = documentId;
        WorkspaceContext.SetDocumentId(documentId);
        await LoadDocumentContextAsync();
    }

    private async Task LoadDocumentContextAsync()
    {
        if (!CanAccessWorkflow || DocumentId == Guid.Empty)
            return;

        loading = true;
        errorMessage = null;
        try
        {
            var loadedRelationships = await CqrsDataProvider.SendAsync<List<DocumentReview.ReadDocumentRelationshipDto>>(
                $"api/DocumentRelationships/endpoint/{(int)DocumentReview.DocumentRelationshipEndpointKind.Document}/{DocumentId}",
                HttpMethod.Get,
                cancellationToken: CancellationToken.None) ?? [];

            var loadedRecords = await CqrsDataProvider.SendAsync<List<DocumentReview.ReadDocumentRelatedRecordDto>>(
                $"api/DocumentRelationships/documents/{DocumentId}/records",
                HttpMethod.Get,
                cancellationToken: CancellationToken.None) ?? [];

            relationships = loadedRelationships;
            records = loadedRecords;
            documentPayments = [];
            paymentAllocations = [];
            selectedPaymentId = null;
            selectedAllocationId = null;
            paymentLookupId = Guid.Empty;
            await LoadDocumentPaymentsAsync();
            BuildTimeline();
        }
        catch
        {
            relationships = [];
            records = [];
            documentPayments = [];
            paymentAllocations = [];
            timeline = [];
            errorMessage = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            loading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task ConfirmRelationshipAsync(DocumentReview.ReadDocumentRelationshipDto relationship)
        => await ReviewRelationshipAsync(relationship, DocumentReview.DocumentRelationshipDecision.Confirm);

    private async Task RejectRelationshipAsync(DocumentReview.ReadDocumentRelationshipDto relationship)
        => await ReviewRelationshipAsync(relationship, DocumentReview.DocumentRelationshipDecision.Reject);

    private async Task ReviewRelationshipAsync(DocumentReview.ReadDocumentRelationshipDto relationship, DocumentReview.DocumentRelationshipDecision decision)
    {
        if (busy || relationship.RowVersion == Guid.Empty)
            return;

        busy = true;
        try
        {
            await CqrsDataProvider.SendAsync<object>(
                $"api/DocumentRelationships/{relationship.Id}/review",
                HttpMethod.Post,
                new DocumentReview.ReviewDocumentRelationshipDto
                {
                    RowVersion = relationship.RowVersion,
                    Decision = decision,
                    Comment = relationshipComment
                },
                cancellationToken: CancellationToken.None);

            relationshipComment = null;
            await LoadDocumentContextAsync();
        }
        catch
        {
            errorMessage = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            busy = false;
        }
    }

    private async Task ConfirmRecordAsync(DocumentReview.ReadDocumentRelatedRecordDto record)
        => await ReviewRecordAsync(record, DocumentReview.DocumentRecordStatus.Confirmed);

    private async Task RejectRecordAsync(DocumentReview.ReadDocumentRelatedRecordDto record)
        => await ReviewRecordAsync(record, DocumentReview.DocumentRecordStatus.Rejected);

    private async Task ReviewRecordAsync(DocumentReview.ReadDocumentRelatedRecordDto record, DocumentReview.DocumentRecordStatus status)
    {
        if (busy || record.RowVersion == Guid.Empty)
            return;

        busy = true;
        try
        {
            await CqrsDataProvider.SendAsync<object>(
                $"api/DocumentRelationships/records/{record.Id}/review",
                HttpMethod.Post,
                new DocumentReview.ReviewDocumentRelatedRecordDto
                {
                    RowVersion = record.RowVersion,
                    Status = status,
                    Comment = recordComment
                },
                cancellationToken: CancellationToken.None);

            recordComment = null;
            await LoadDocumentContextAsync();
        }
        catch
        {
            errorMessage = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            busy = false;
        }
    }

    private async Task LoadDocumentPaymentsAsync()
    {
        paymentsLoading = true;
        paymentsError = null;
        try
        {
            var endpoint = $"api/DocumentRelationships/endpoint/{(int)DocumentReview.DocumentRelationshipEndpointKind.Document}/{DocumentId}";
            var endpointRelationships = await CqrsDataProvider.SendAsync<List<DocumentReview.ReadDocumentRelationshipDto>>(
                endpoint,
                HttpMethod.Get,
                cancellationToken: CancellationToken.None) ?? [];

            var paymentIds = endpointRelationships
                .Where(r => r.SourceEntityKind == DocumentReview.DocumentRelationshipEndpointKind.Payment || r.TargetEntityKind == DocumentReview.DocumentRelationshipEndpointKind.Payment)
                .SelectMany(r => new[]
                {
                    r.SourceEntityKind == DocumentReview.DocumentRelationshipEndpointKind.Payment ? r.SourceEntityId : Guid.Empty,
                    r.TargetEntityKind == DocumentReview.DocumentRelationshipEndpointKind.Payment ? r.TargetEntityId : Guid.Empty
                })
                .Where(id => id != Guid.Empty)
                .Distinct()
                .ToList();

            var payments = new List<ReadDocumentPaymentDto>();
            foreach (var paymentId in paymentIds)
            {
                var payment = await CqrsDataProvider.SendAsync<ReadDocumentPaymentDto>($"api/DocumentPayments/{paymentId}", HttpMethod.Get, cancellationToken: CancellationToken.None);
                if (payment is not null)
                    payments.Add(payment);
            }

            documentPayments = payments;
            selectedPaymentId = payments.FirstOrDefault()?.Id;
            paymentLookupId = selectedPaymentId ?? Guid.Empty;
            if (selectedPaymentId is { } selected)
                await LoadAllocationsAsync(selected);
        }
        catch
        {
            paymentsError = LanguageService.T("Documents.Review.RequestFailed");
            documentPayments = [];
        }
        finally
        {
            paymentsLoading = false;
        }
    }

    private async Task CreateOrRetryPaymentAsync()
    {
        if (!CanCreatePayment) return;
        if (paymentCreate.BookingDate is null
            || paymentCreate.Amount is not { } paymentAmount
            || paymentAmount <= 0
            || string.IsNullOrWhiteSpace(paymentCreate.Currency))
        {
            paymentsError = LanguageService.T("Documents.Review.PaymentAllocations.RequiredFields");
            return;
        }

        paymentCreate.Currency = paymentCreate.Currency.Trim().ToUpperInvariant();
        paymentBusy = true;
        paymentsLoading = true;
        try
        {
            paymentCreate.DocumentId = DocumentId;
            paymentCreate.IdempotencyKey = string.IsNullOrWhiteSpace(paymentCreate.IdempotencyKey)
                ? Guid.NewGuid().ToString("N")
                : paymentCreate.IdempotencyKey;

            var payment = await CqrsDataProvider.SendAsync<ReadDocumentPaymentDto>("api/DocumentPayments", HttpMethod.Post, paymentCreate, cancellationToken: CancellationToken.None);
            if (payment is null)
            {
                paymentsError = LanguageService.T("Documents.Review.RequestFailed");
                return;
            }

            paymentsError = null;
            UpsertPayment(payment, true);
            await LoadAllocationsAsync(payment.Id);
            BuildTimeline();
        }
        catch
        {
            paymentsError = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            paymentsLoading = false;
            paymentBusy = false;
        }
    }

    private async Task LoadPaymentByLookupAsync()
    {
        if (!CanLoadPayment) return;
        await LoadPaymentByIdAsync(paymentLookupId, true);
    }

    private async Task LoadPaymentByIdAsync(Guid paymentId, bool loadAllocations)
    {
        paymentBusy = true;
        paymentsLoading = true;
        try
        {
            var payment = await CqrsDataProvider.SendAsync<ReadDocumentPaymentDto>($"api/DocumentPayments/{paymentId}", HttpMethod.Get, cancellationToken: CancellationToken.None);
            if (payment is null)
            {
                paymentsError = LanguageService.T("Documents.Review.PaymentAllocations.PaymentNotFound");
                return;
            }

            paymentsError = null;
            UpsertPayment(payment, true);
            if (loadAllocations)
                await LoadAllocationsAsync(payment.Id);
            BuildTimeline();
        }
        catch
        {
            paymentsError = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            paymentsLoading = false;
            paymentBusy = false;
        }
    }

    private async Task RefreshPaymentAllocationsAsync()
    {
        if (!CanLoadPaymentAllocations || CurrentPayment is not { } payment) return;
        await LoadAllocationsAsync(payment.Id, selectedAllocationId);
    }

    private async Task LoadAllocationsAsync(Guid paymentId, Guid? preferredAllocationId = null)
    {
        allocationsLoading = true;
        allocationsError = null;
        try
        {
            var allocations = await CqrsDataProvider.SendAsync<List<ReadDocumentInvoiceAllocationDto>>($"api/DocumentPayments/{paymentId}/allocations", HttpMethod.Get, cancellationToken: CancellationToken.None) ?? [];
            paymentAllocations = allocations;

            var selected = allocations.FirstOrDefault(a => a.Id == preferredAllocationId)
                ?? allocations.FirstOrDefault(a => a.Id == selectedAllocationId)
                ?? allocations.FirstOrDefault();
            selectedAllocationId = selected?.Id;

            if (selected is not null)
                await LoadAllocationDetailAsync(selected.Id);
            else
                allocationReviewComment = null;
        }
        catch
        {
            allocationsError = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            allocationsLoading = false;
        }
    }

    private void SelectPayment(Guid paymentId)
    {
        if (paymentBusy) return;
        var payment = documentPayments.FirstOrDefault(p => p.Id == paymentId);
        if (payment is null) return;
        selectedPaymentId = paymentId;
        paymentLookupId = paymentId;
        _ = InvokeAsync(async () => await LoadAllocationsAsync(paymentId));
    }

    private void SelectAllocation(Guid allocationId)
    {
        if (paymentBusy || allocationsLoading) return;
        selectedAllocationId = allocationId;
        _ = InvokeAsync(async () => await LoadAllocationDetailAsync(allocationId));
    }

    private async Task LoadAllocationDetailAsync(Guid allocationId)
    {
        try
        {
            var allocation = await CqrsDataProvider.SendAsync<ReadDocumentInvoiceAllocationDto>($"api/DocumentPayments/allocations/{allocationId}", HttpMethod.Get, cancellationToken: CancellationToken.None);
            if (allocation is null)
            {
                allocationsError = LanguageService.T("Documents.Review.PaymentAllocations.AllocationNotFound");
                return;
            }

            allocationsError = null;
            paymentAllocations = [.. paymentAllocations.Select(a => a.Id == allocation.Id ? allocation : a)];
            selectedAllocationId = allocation.Id;
        }
        catch
        {
            allocationsError = LanguageService.T("Documents.Review.RequestFailed");
        }
    }

    private async Task ProposeAllocationAsync()
    {
        var payment = CurrentPayment;
        if (!CanProposeAllocation || payment is null) return;

        paymentBusy = true;
        try
        {
            allocationProposal.Currency = string.IsNullOrWhiteSpace(allocationProposal.Currency)
                ? CurrentPayment?.Currency
                : allocationProposal.Currency;
            allocationProposal.IdempotencyKey = string.IsNullOrWhiteSpace(allocationProposal.IdempotencyKey)
                ? Guid.NewGuid().ToString("N")
                : allocationProposal.IdempotencyKey;

            var proposed = await CqrsDataProvider.SendAsync<ReadDocumentInvoiceAllocationDto>($"api/DocumentPayments/{payment.Id}/allocations", HttpMethod.Post, allocationProposal, cancellationToken: CancellationToken.None);
            if (proposed is null)
            {
                await LoadAllocationsAsync(payment.Id, selectedAllocationId);
                return;
            }

            allocationsError = null;
            selectedAllocationId = proposed.Id;
            await LoadAllocationsAsync(payment.Id, proposed.Id);
            BuildTimeline();
        }
        catch
        {
            allocationsError = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            paymentBusy = false;
        }
    }

    private Task ConfirmAllocationAsync() => ReviewAllocationAsync("Confirm");

    private Task RejectAllocationAsync() => ReviewAllocationAsync("Reject");

    private async Task ReviewAllocationAsync(string decision)
    {
        if (!CanReviewAllocation || CurrentAllocation is not { } allocation || CurrentPayment is not { } payment) return;
        if (string.Equals(decision, "Confirm", StringComparison.OrdinalIgnoreCase) && CurrentAllocationBlocksConfirmation) return;

        paymentBusy = true;
        try
        {
            var response = await CqrsDataProvider.SendAsync<ReadDocumentInvoiceAllocationDto>($"api/DocumentPayments/allocations/{allocation.Id}/review", HttpMethod.Put,
                new ReviewDocumentInvoiceAllocationDto
                {
                    RowVersion = allocation.RowVersion,
                    Decision = decision,
                    Comment = allocationReviewComment
                },
                cancellationToken: CancellationToken.None);

            if (response is null)
            {
                await LoadAllocationsAsync(payment.Id, allocation.Id);
                return;
            }

            allocationsError = null;
            selectedAllocationId = response.Id;
            await LoadAllocationsAsync(payment.Id, response.Id);
            BuildTimeline();
        }
        catch
        {
            allocationsError = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            paymentBusy = false;
        }
    }

    private static bool HasReasonCode(IEnumerable<string>? reasonCodes, params string[] candidates) =>
        reasonCodes?.Any(reason => candidates.Any(candidate => reason.Contains(candidate, StringComparison.OrdinalIgnoreCase))) == true;

    private void UpsertPayment(ReadDocumentPaymentDto payment, bool select)
    {
        var existing = documentPayments.FirstOrDefault(p => p.Id == payment.Id);
        documentPayments = existing is null
            ? [.. documentPayments, payment]
            : [.. documentPayments.Select(p => p.Id == payment.Id ? payment : p)];

        if (select)
        {
            selectedPaymentId = payment.Id;
            paymentLookupId = payment.Id;
        }
    }

    private void BuildTimeline()
    {
        var entries = new List<string>();

        foreach (var relationship in relationships)
        {
            entries.Add($"{RelationshipKindText(relationship.Kind)} · {RelationshipStatusText(relationship.Status)}");
            foreach (var reviewEvent in relationship.ReviewEvents)
                entries.Add($"{reviewEvent.At:u} · {reviewEvent.ActorUserId} · {RelationshipStatusText(reviewEvent.NewStatus)}");
        }

        foreach (var record in records)
        {
            entries.Add($"{RecordKindText(record.Kind)} · {RecordStatusText(record.Status)}");
            foreach (var reviewEvent in record.ReviewEvents)
                entries.Add($"{reviewEvent.At:u} · {reviewEvent.ActorUserId} · {RecordStatusText(reviewEvent.NewStatus)}");
        }

        foreach (var allocation in paymentAllocations)
        {
            entries.Add($"{AllocationStatusText(allocation.Status)} · {allocation.Amount} {allocation.PaymentCurrency}");
            foreach (var reviewEvent in allocation.ReviewEvents)
                entries.Add($"{FormatAllocationTimestamp(reviewEvent.Timestamp)} · {reviewEvent.Actor} · {AllocationStatusText(reviewEvent.NewStatus)}");
        }

        timeline = [.. entries.OrderByDescending(x => x, StringComparer.OrdinalIgnoreCase)];
    }

    private string RelationshipKindText(DocumentReview.DocumentRelationshipKind kind) => LanguageService.T($"Documents.Relationships.Kind.{kind}");
    private string RelationshipStatusText(DocumentReview.DocumentRelationshipStatus status) => LanguageService.T($"Documents.Relationships.Status.{status}");
    private string RecordKindText(DocumentReview.DocumentRecordKind kind) => LanguageService.T($"Documents.Relationships.RecordKind.{kind}");
    private string RecordStatusText(DocumentReview.DocumentRecordStatus status) => LanguageService.T($"Documents.Relationships.RecordStatus.{status}");
    private string PaymentStatusText(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return LanguageService.T("Documents.Review.PaymentAllocations.UnknownStatus");
        var key = $"Documents.Review.PaymentAllocations.Status.{status}";
        var text = LanguageService.T(key);
        return string.Equals(text, key, StringComparison.Ordinal) ? status : text;
    }

    private string AllocationStatusText(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return LanguageService.T("Documents.Review.PaymentAllocations.UnknownStatus");
        var key = $"Documents.Review.PaymentAllocations.AllocationStatus.{status}";
        var text = LanguageService.T(key);
        return string.Equals(text, key, StringComparison.Ordinal) ? status : text;
    }

    private static Color AllocationStatusColor(string? status) => status?.ToLowerInvariant() switch
    {
        "confirmed" => Color.Success,
        "rejected" => Color.Error,
        "proposed" => Color.Warning,
        _ => Color.Default
    };

    private static bool IsAllocationProposed(string? status) =>
        string.Equals(status, "proposed", StringComparison.OrdinalIgnoreCase)
        || string.Equals(status, "pending", StringComparison.OrdinalIgnoreCase);

    private static string FormatAllocationTimestamp(DateTimeOffset? value) =>
        value?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "-";

    private string AllocationReasonText(string reasonCode) => reasonCode;

    private sealed class CreateDocumentPaymentDto
    {
        public string? IdempotencyKey { get; set; }
        public Guid? DocumentId { get; set; }
        public Guid? ExtractionId { get; set; }
        public string? AccountReference { get; set; }
        public DateOnly? BookingDate { get; set; }
        public DateOnly? ValueDate { get; set; }
        public decimal? Amount { get; set; }
        public string? Currency { get; set; }
        public string? BankReference { get; set; }
        public string? RemittanceInformation { get; set; }
    }

    private sealed class ReadDocumentPaymentDto
    {
        public Guid Id { get; set; }
        public Guid DocumentId { get; set; }
        public DateOnly? PaymentDate { get; set; }
        public decimal? Amount { get; set; }
        public string? Currency { get; set; }
        public string? ReconciliationStatus { get; set; }
        public List<string> ReasonCodes { get; set; } = [];
        public Guid RowVersion { get; set; }
        public ReadDocumentBankTransactionEvidenceDto? BankEvidence { get; set; }
        public List<ReadDocumentInvoiceAllocationSummaryDto> Allocations { get; set; } = [];
    }

    private sealed class ReadDocumentBankTransactionEvidenceDto
    {
        public string? Provider { get; set; }
        public string? ExternalReference { get; set; }
        public string? AccountIbanMasked { get; set; }
        public string? BookingText { get; set; }
    }

    private sealed class ReadDocumentInvoiceAllocationSummaryDto
    {
        public Guid Id { get; set; }
        public string? Status { get; set; }
        public decimal? Amount { get; set; }
        public string? Currency { get; set; }
    }

    private sealed class ProposeDocumentInvoiceAllocationDto
    {
        public Guid InvoiceCandidateId { get; set; }
        public decimal? Amount { get; set; }
        public string? Currency { get; set; }
        public string? IdempotencyKey { get; set; }
        public string? Comment { get; set; }
    }

    private sealed class ReviewDocumentInvoiceAllocationDto
    {
        public Guid RowVersion { get; set; }
        public string? Decision { get; set; }
        public string? Comment { get; set; }
    }

    private sealed class ReadDocumentInvoiceAllocationDto
    {
        public Guid Id { get; set; }
        public Guid PaymentId { get; set; }
        public Guid InvoiceCandidateId { get; set; }
        public string? Status { get; set; }
        public decimal? Amount { get; set; }
        public string? PaymentCurrency { get; set; }
        public string? InvoiceCurrency { get; set; }
        public bool IsCurrencyMismatch { get; set; }
        public bool IsOverpayment { get; set; }
        public List<string> ReasonCodes { get; set; } = [];
        public Guid RowVersion { get; set; }
        public List<ReadDocumentInvoiceAllocationReviewEventDto> ReviewEvents { get; set; } = [];
    }

    private sealed class ReadDocumentInvoiceAllocationReviewEventDto
    {
        public string? Actor { get; set; }
        public DateTimeOffset? Timestamp { get; set; }
        public string? PreviousStatus { get; set; }
        public string? NewStatus { get; set; }
        public string? Comment { get; set; }
    }
}
