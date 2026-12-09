using DocumentNavi.Services.Documents;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Razor.Cqrs;
using Razor.Grid;
using Razor.Http;
using System.Net;
using DocumentNavi.Models.Crm;

namespace DocumentNavi.Components.Pages.Crm.DocumentAi;

/// <summary>Optional downstream workflow for party matching and invoice-candidate maintenance on released data.</summary>
public partial class DocumentWorkflowOptional
{
    private bool loadingAcceptedExtraction;
    private bool partyMatchesLoading;
    private bool invoiceCandidatesLoading;
    private bool searchingWorkflow;
    private bool isSubmitting;
    private int currentStep;
    private string? workflowError;
    private string? workflowSearchError;
    private string? workflowSearchText;
    private string? partyMatchesError;
    private string? invoiceCandidatesError;
    private ReadDocumentExtractionDto? acceptedExtraction;
    private ReadDocumentPartyMatchesResultDto? partyMatches;
    private IReadOnlyList<ReadDocumentInvoiceCandidateDto> invoiceCandidates = [];
    private IReadOnlyList<OptionalWorkflowSearchResult> workflowResults = [];
    private Guid? selectedInvoiceCandidateId;
    private Guid? submittingNewContactCandidateId;
    private readonly ReviewDocumentInvoiceCandidateDto invoiceCandidateEdit = new();
    private readonly Dictionary<Guid, CreateDocumentPartyContactDto> newContactDrafts = [];
    private readonly SemaphoreSlim requestLock = new(1, 1);
    private string? requestEndpoint;
    private ApiErrorResponse? requestError;

    private sealed class OptionalWorkflowSearchResult
    {
        public Guid DocumentId { get; init; }
        public string Title { get; init; } = string.Empty;
    }

    /// <summary>Document identity in optional workflow context.</summary>
    [Parameter]
    public Guid DocumentId { get; set; }

    [Inject]
    private ICqrsDataProvider CqrsDataProvider { get; set; } = default!;

    [Inject]
    private IApiExceptionNotifier ApiErrors { get; set; } = default!;

    [Inject]
    private DocumentWorkspaceContextState WorkspaceContext { get; set; } = default!;

    private Guid loadedDocumentId;

    private bool CanAccessWorkflow { get; set; }
    private bool CanSearchWorkflow => CanAccessWorkflow && !searchingWorkflow && !string.IsNullOrWhiteSpace(workflowSearchText);
    private IReadOnlyList<ReadDocumentPartyMatchDto> PartyCandidates => partyMatches?.Matches ?? [];
    private IReadOnlyList<ReadDocumentPartyNewContactProposalDto> PartyNewContactrProposals => partyMatches?.NewContactProposals ?? [];
    private ReadDocumentInvoiceCandidateDto? CurrentInvoiceCandidate => selectedInvoiceCandidateId is { } id
        ? invoiceCandidates.FirstOrDefault(c => c.Id == id)
        : invoiceCandidates.FirstOrDefault();
    private bool HasBusinessReadiness => acceptedExtraction?.FinancialReadinessStatus == DocumentFinancialReadinessStatus.Ready;
    private bool HasApprovedInvoiceCandidate => invoiceCandidates.Any(c => c.Status == DocumentInvoiceCandidateStatus.Validated);
    private bool CanReviewPartyMatches => CanAccessWorkflow && !loadingAcceptedExtraction && !partyMatchesLoading && !isSubmitting && acceptedExtraction is not null;
    private bool CanManageInvoiceCandidates => CanAccessWorkflow && !loadingAcceptedExtraction && !invoiceCandidatesLoading && !isSubmitting
        && acceptedExtraction is { IsAccepted: true, ApprovalStatus: DocumentApprovalStatus.Approved };
    private bool CanCreateInvoiceCandidate => CanManageInvoiceCandidates;
    private bool CanReconcileInvoiceCandidate => CanManageInvoiceCandidates && CurrentInvoiceCandidate?.RequiresSourceReconciliation == true;
    private bool CanReviewInvoiceCandidate => CanManageInvoiceCandidates && CurrentInvoiceCandidate is not null;
    private bool IsWorkflowInputDisabled => busy || loadingAcceptedExtraction || isSubmitting;
    private bool busy => isSubmitting;

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        CanAccessWorkflow = CurrentUser.IsAuthenticated && await CurrentUser.IsInRole("admin");
        await base.OnInitializedAsync();
        ApiErrors.ExceptionCaptured += CaptureApiErrorAsync;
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
        await LoadWorkflowAsync();
    }

    /// <summary>Detaches subscriptions.</summary>
    public void Dispose()
    {
        ApiErrors.ExceptionCaptured -= CaptureApiErrorAsync;
        GC.SuppressFinalize(this);
    }

    private Task CaptureApiErrorAsync(ApiExceptionNotification notification)
    {
        if (notification.Endpoint.TrimStart('/') == requestEndpoint?.TrimStart('/'))
            requestError = notification.Error;
        return Task.CompletedTask;
    }

    private Task OnWorkflowSearchChanged(string? value)
    {
        workflowSearchText = value;
        workflowSearchError = null;
        if (string.IsNullOrWhiteSpace(value))
            workflowResults = [];
        return Task.CompletedTask;
    }

    private async Task SearchWorkflowAsync()
    {
        if (!CanSearchWorkflow)
            return;

        searchingWorkflow = true;
        workflowSearchError = null;
        workflowResults = [];
        acceptedExtraction = null;
        partyMatches = null;
        newContactDrafts.Clear();
        invoiceCandidates = [];
        selectedInvoiceCandidateId = null;
        workflowError = null;

        try
        {
            var search = workflowSearchText?.Trim();
            if (string.IsNullOrWhiteSpace(search))
            {
                workflowSearchError = LanguageService.T("Documents.Review.InvoiceCandidates.Empty");
                return;
            }

            var query = new Dictionary<string, string?>
            {
                ["globalFilter"] = search,
                ["approvalStatus"] = DocumentApprovalStatus.Approved.ToString()
            };

            var page = await CqrsDataProvider.SendAsync<GridResponse<DocumentMetadata>>(
                "api/Documents",
                HttpMethod.Get,
                queryParameters: query,
                cancellationToken: CancellationToken.None);

            var items = page?.Items ?? [];
            var eligible = new List<OptionalWorkflowSearchResult>();

            foreach (var item in items.Take(25))
            {
                if (await IsWorkflowEligibleAsync(item.Id))
                {
                    eligible.Add(new OptionalWorkflowSearchResult
                    {
                        DocumentId = item.Id,
                        Title = string.IsNullOrWhiteSpace(item.Title) ? item.OriginalFileName : item.Title
                    });
                }
            }

            workflowResults = [.. eligible.OrderBy(r => r.Title, StringComparer.OrdinalIgnoreCase)];

            if (workflowResults.Count == 0)
                workflowSearchError = LanguageService.T("Documents.Review.InvoiceCandidates.Empty");
        }
        catch
        {
            workflowSearchError = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            searchingWorkflow = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task<bool> IsWorkflowEligibleAsync(Guid documentId)
    {
        try
        {
            var accepted = await CqrsDataProvider.SendAsync<ReadDocumentExtractionDto>(
                $"api/Documents/{documentId}/extraction?target=Accepted",
                HttpMethod.Get,
                cancellationToken: CancellationToken.None);
            if (accepted is null || !accepted.IsAccepted || accepted.ApprovalStatus != DocumentApprovalStatus.Approved)
                return false;
        }
        catch
        {
            return false;
        }

        try
        {
            var matches = await CqrsDataProvider.SendAsync<ReadDocumentPartyMatchesResultDto>(
                $"api/DocumentParties/document/{documentId}",
                HttpMethod.Get,
                cancellationToken: CancellationToken.None);
            if (matches?.Matches.Count > 0)
                return true;
        }
        catch
        {
        }

        try
        {
            var candidates = await CqrsDataProvider.SendAsync<List<ReadDocumentInvoiceCandidateDto>>(
                $"api/DocumentInvoiceCandidates/document/{documentId}",
                HttpMethod.Get,
                cancellationToken: CancellationToken.None);
            if (candidates?.Count > 0)
                return true;
        }
        catch
        {
        }

        return false;
    }

    private async Task SelectWorkflowDocumentAsync(Guid documentId)
    {
        DocumentId = documentId;
        WorkspaceContext.SetDocumentId(documentId);
        await LoadWorkflowAsync();
    }

    private async Task LoadWorkflowAsync()
    {
        if (!CanAccessWorkflow)
            return;

        if (DocumentId == Guid.Empty)
        {
            acceptedExtraction = null;
            partyMatches = null;
            newContactDrafts.Clear();
            invoiceCandidates = [];
            selectedInvoiceCandidateId = null;
            workflowError = null;
            return;
        }

        await LoadAcceptedExtractionAsync();
        if (acceptedExtraction is null)
            return;

        await RefreshPartyMatchesAsync();
        await RefreshInvoiceCandidatesAsync();
    }

    private async Task LoadAcceptedExtractionAsync()
    {
        loadingAcceptedExtraction = true;
        workflowError = null;
        try
        {
            acceptedExtraction = await CqrsDataProvider.SendAsync<ReadDocumentExtractionDto>(
                $"api/Documents/{DocumentId}/extraction?target=Accepted",
                HttpMethod.Get,
                cancellationToken: CancellationToken.None);

            if (acceptedExtraction is null)
                workflowError = LanguageService.T("Documents.Workspace.CapabilityUnavailable");
        }
        catch
        {
            acceptedExtraction = null;
            workflowError = LanguageService.T("Documents.Pipeline.LoadError");
        }
        finally
        {
            loadingAcceptedExtraction = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task RefreshPartyMatchesAsync()
    {
        if (DocumentId == Guid.Empty)
            return;

        partyMatchesLoading = true;
        partyMatchesError = null;
        try
        {
            partyMatches = await CqrsDataProvider.SendAsync<ReadDocumentPartyMatchesResultDto>(
                $"api/DocumentParties/document/{DocumentId}",
                HttpMethod.Get,
                cancellationToken: CancellationToken.None)
                ?? new ReadDocumentPartyMatchesResultDto { DocumentId = DocumentId, Matches = [], NewContactProposals = [] };
            SyncNewContactProposalDrafts();
        }
        catch
        {
            partyMatches = new ReadDocumentPartyMatchesResultDto { DocumentId = DocumentId, Matches = [], NewContactProposals = [] };
            newContactDrafts.Clear();
            partyMatchesError = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            partyMatchesLoading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task ApplyPartyDecisionAsync(ReadDocumentPartyMatchDto match, DocumentPartyMatchDecision decision, string? comment = null)
    {
        if (!CanReviewPartyMatches || partyMatches is null || match.CandidateId == Guid.Empty)
            return;

        isSubmitting = true;
        partyMatchesError = null;
        try
        {
            await CqrsDataProvider.SendAsync<object>(
                $"api/DocumentParties/document/{DocumentId}/decision",
                HttpMethod.Post,
                new ReviewDocumentPartyMatchDecisionDto
                {
                    CandidateId = match.CandidateId,
                    Decision = decision,
                    RowVersion = partyMatches.RowVersion,
                    Comment = comment
                },
                cancellationToken: CancellationToken.None);

            await RefreshPartyMatchesAsync();
        }
        catch
        {
            partyMatchesError = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            isSubmitting = false;
        }
    }

    private Task ConfirmPartyMatchAsync(ReadDocumentPartyMatchDto match) => ApplyPartyDecisionAsync(match, DocumentPartyMatchDecision.Confirm);

    private Task RejectPartyMatchAsync(ReadDocumentPartyMatchDto match) => ApplyPartyDecisionAsync(match, DocumentPartyMatchDecision.Reject);

    private Task NoMatchPartyAsync(ReadDocumentPartyMatchDto match)
        => ApplyPartyDecisionAsync(match, DocumentPartyMatchDecision.Reject, LanguageService.T("Documents.OptionalWorkflow.Parties.NoMatch"));

    private bool IsSubmittingNewContactProposal(ReadDocumentPartyNewContactProposalDto proposal) =>
        submittingNewContactCandidateId == proposal.CandidateId;

    private CreateDocumentPartyContactDto GetNewContactDraft(ReadDocumentPartyNewContactProposalDto proposal)
    {
        if (newContactDrafts.TryGetValue(proposal.CandidateId, out var existing))
            return existing;

        var created = new CreateDocumentPartyContactDto
        {
            CandidateId = proposal.CandidateId,
            RowVersion = partyMatches?.RowVersion ?? string.Empty,
            Title = proposal.Title,
            FamilyName = proposal.FamilyName,
            GivenName = proposal.GivenName,
            CompanyName = proposal.CompanyName,
            Iban = proposal.Iban,
            VatId = proposal.VatId,
            Description = LanguageService.T("Documents.OptionalWorkflow.Parties.NewContact.DefaultDescription")
        };

        newContactDrafts[proposal.CandidateId] = created;
        return created;
    }

    private void SyncNewContactProposalDrafts()
    {
        if (partyMatches is null)
        {
            newContactDrafts.Clear();
            return;
        }

        var active = partyMatches.NewContactProposals.Select(p => p.CandidateId).ToHashSet();
        foreach (var stale in newContactDrafts.Keys.Where(id => !active.Contains(id)).ToArray())
            newContactDrafts.Remove(stale);

        foreach (var proposal in partyMatches.NewContactProposals)
        {
            if (!newContactDrafts.TryGetValue(proposal.CandidateId, out var draft))
            {
                draft = GetNewContactDraft(proposal);
            }
            else
            {
                draft.RowVersion = partyMatches.RowVersion;
                draft.CandidateId = proposal.CandidateId;
            }
        }
    }

    private async Task SubmitNewContactProposalAsync(ReadDocumentPartyNewContactProposalDto proposal)
    {
        if (!CanReviewPartyMatches || partyMatches is null || proposal.CandidateId == Guid.Empty)
            return;

        var draft = GetNewContactDraft(proposal);
        if (string.IsNullOrWhiteSpace(draft.Description))
        {
            partyMatchesError = LanguageService.T("Documents.OptionalWorkflow.Parties.NewContact.DescriptionRequired");
            return;
        }

        isSubmitting = true;
        submittingNewContactCandidateId = proposal.CandidateId;
        partyMatchesError = null;
        try
        {
            draft.CandidateId = proposal.CandidateId;
            draft.RowVersion = partyMatches.RowVersion;
            draft.Title = draft.Title?.Trim() ?? string.Empty;
            draft.FamilyName = draft.FamilyName?.Trim() ?? string.Empty;
            draft.GivenName = draft.GivenName?.Trim() ?? string.Empty;
            draft.CompanyName = string.IsNullOrWhiteSpace(draft.CompanyName) ? null : draft.CompanyName.Trim();
            draft.Description = draft.Description.Trim();
            draft.PaymodeId = string.IsNullOrWhiteSpace(draft.PaymodeId) ? null : draft.PaymodeId.Trim();
            draft.LimitId = string.IsNullOrWhiteSpace(draft.LimitId) ? null : draft.LimitId.Trim();
            draft.Iban = string.IsNullOrWhiteSpace(draft.Iban) ? null : draft.Iban.Trim();
            draft.VatId = string.IsNullOrWhiteSpace(draft.VatId) ? null : draft.VatId.Trim();

            await SendAsync<object>(
                $"api/DocumentParties/document/{DocumentId}/new-contact",
                HttpMethod.Post,
                draft,
                cancellationToken: CancellationToken.None);

            await RefreshPartyMatchesAsync();
        }
        catch (OptionalWorkflowRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.Conflict)
        {
            await RefreshPartyMatchesAsync();
            partyMatchesError = LanguageService.T("documents.extraction_concurrency_conflict");
            await InvokeAsync(StateHasChanged);
        }
        catch (OptionalWorkflowRequestException ex) when (ex.Error.Status == (int)HttpStatusCode.NotFound)
        {
            await RefreshPartyMatchesAsync();
            partyMatchesError = LanguageService.T("Documents.OptionalWorkflow.Parties.NewContact.ProposalNotAvailable");
            await InvokeAsync(StateHasChanged);
        }
        catch (OptionalWorkflowRequestException ex)
        {
            partyMatchesError = PartyErrorText(ex.Error);
        }
        catch
        {
            partyMatchesError = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            submittingNewContactCandidateId = null;
            isSubmitting = false;
        }
    }

    private async Task RefreshInvoiceCandidatesAsync()
    {
        if (DocumentId == Guid.Empty)
            return;

        invoiceCandidatesLoading = true;
        invoiceCandidatesError = null;
        try
        {
            var loaded = await CqrsDataProvider.SendAsync<List<ReadDocumentInvoiceCandidateDto>>(
                $"api/DocumentInvoiceCandidates/document/{DocumentId}",
                HttpMethod.Get,
                cancellationToken: CancellationToken.None) ?? [];

            invoiceCandidates = loaded;
            var preferred = loaded.FirstOrDefault(c => c.Id == selectedInvoiceCandidateId)
                            ?? loaded.FirstOrDefault();
            if (preferred is not null)
                SyncInvoiceCandidateEdit(preferred);
            else
                selectedInvoiceCandidateId = null;
        }
        catch
        {
            invoiceCandidates = [];
            selectedInvoiceCandidateId = null;
            invoiceCandidatesError = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            invoiceCandidatesLoading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private void SyncInvoiceCandidateEdit(ReadDocumentInvoiceCandidateDto candidate)
    {
        selectedInvoiceCandidateId = candidate.Id;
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
        invoiceCandidateEdit.Lines = candidate.Lines.Select(line => new ReviewDocumentInvoiceCandidateLineDto
        {
            Position = line.Position,
            Description = line.Description,
            Quantity = line.Quantity,
            UnitPrice = line.UnitPrice,
            NetAmount = line.NetAmount,
            TaxAmount = line.TaxAmount,
            GrossAmount = line.GrossAmount,
            TaxRatePercent = line.TaxRatePercent,
            TaxSemantics = line.TaxSemantics
        }).ToList();
        invoiceCandidateEdit.TaxBreakdowns = candidate.TaxBreakdowns.Select(tax => new ReviewDocumentInvoiceCandidateTaxBreakdownDto
        {
            Category = tax.Category,
            TaxRatePercent = tax.TaxRatePercent,
            NetAmount = tax.NetAmount,
            TaxAmount = tax.TaxAmount,
            GrossAmount = tax.GrossAmount,
            TaxSemantics = tax.TaxSemantics
        }).ToList();
    }

    private void SelectInvoiceCandidate(Guid candidateId)
    {
        var candidate = invoiceCandidates.FirstOrDefault(c => c.Id == candidateId);
        if (candidate is null)
            return;

        SyncInvoiceCandidateEdit(candidate);
    }

    private async Task CreateOrRetryInvoiceCandidateAsync()
    {
        if (!CanCreateInvoiceCandidate)
            return;

        isSubmitting = true;
        invoiceCandidatesError = null;
        try
        {
            var created = await CqrsDataProvider.SendAsync<ReadDocumentInvoiceCandidateDto>(
                $"api/DocumentInvoiceCandidates/document/{DocumentId}",
                HttpMethod.Post,
                cancellationToken: CancellationToken.None);

            if (created is not null)
            {
                var existing = invoiceCandidates.FirstOrDefault(c => c.Id == created.Id);
                invoiceCandidates = existing is null
                    ? [.. invoiceCandidates, created]
                    : [.. invoiceCandidates.Select(c => c.Id == created.Id ? created : c)];
                SyncInvoiceCandidateEdit(created);
            }
            else
            {
                await RefreshInvoiceCandidatesAsync();
            }
        }
        catch
        {
            invoiceCandidatesError = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            isSubmitting = false;
        }
    }

    private async Task ReconcileInvoiceCandidateAsync()
    {
        if (!CanReconcileInvoiceCandidate || CurrentInvoiceCandidate is not { } candidate)
            return;

        isSubmitting = true;
        invoiceCandidatesError = null;
        try
        {
            var reconciled = await CqrsDataProvider.SendAsync<ReadDocumentInvoiceCandidateDto>(
                $"api/DocumentInvoiceCandidates/document/{DocumentId}/reconcile/{candidate.RowVersion}",
                HttpMethod.Post,
                cancellationToken: CancellationToken.None);

            if (reconciled is not null)
            {
                invoiceCandidates = [.. invoiceCandidates.Select(c => c.Id == reconciled.Id ? reconciled : c)];
                SyncInvoiceCandidateEdit(reconciled);
            }
            else
            {
                await RefreshInvoiceCandidatesAsync();
            }
        }
        catch
        {
            invoiceCandidatesError = LanguageService.T("Documents.Review.RequestFailed");
        }
        finally
        {
            isSubmitting = false;
        }
    }

    private async Task ReviewInvoiceCandidateAsync()
    {
        if (!CanReviewInvoiceCandidate || CurrentInvoiceCandidate is not { } active)
            return;

        isSubmitting = true;
        invoiceCandidatesError = null;
        try
        {
            var reviewed = await CqrsDataProvider.SendAsync<ReadDocumentInvoiceCandidateDto>(
                $"api/DocumentInvoiceCandidates/document/{DocumentId}/review",
                HttpMethod.Put,
                new ReviewDocumentInvoiceCandidateDto
                {
                    CandidateId = active.Id,
                    RowVersion = active.RowVersion,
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
                },
                cancellationToken: CancellationToken.None);

            if (reviewed is not null)
            {
                invoiceCandidates = [.. invoiceCandidates.Select(c => c.Id == reviewed.Id ? reviewed : c)];
                SyncInvoiceCandidateEdit(reviewed);
            }
            else
            {
                await RefreshInvoiceCandidatesAsync();
            }
        }
        catch
        {
            invoiceCandidatesError = LanguageService.T("Documents.Review.InvoiceCandidates.Conflict");
            await RefreshInvoiceCandidatesAsync();
        }
        finally
        {
            isSubmitting = false;
        }
    }

    private void NextStep()
    {
        if (currentStep < 2)
            currentStep++;
    }

    private void PreviousStep()
    {
        if (currentStep > 0)
            currentStep--;
    }

    private void GoToStep(int step)
    {
        currentStep = Math.Clamp(step, 0, 2);
    }

    private static Color PartyStatusColor(DocumentPartyMatchStatus status) => status switch
    {
        DocumentPartyMatchStatus.Confirmed => Color.Success,
        DocumentPartyMatchStatus.Rejected => Color.Error,
        _ => Color.Warning
    };

    private static Color InvoiceCandidateStatusColor(DocumentInvoiceCandidateStatus status) => status switch
    {
        DocumentInvoiceCandidateStatus.Validated => Color.Success,
        DocumentInvoiceCandidateStatus.Rejected => Color.Error,
        DocumentInvoiceCandidateStatus.Superseded => Color.Default,
        _ => Color.Warning
    };

    private static bool IsPartyConfirmed(ReadDocumentPartyMatchDto match) =>
        string.Equals(match.Status.ToString(), "Confirmed", StringComparison.OrdinalIgnoreCase);

    private static bool IsPartyRejected(ReadDocumentPartyMatchDto match) =>
        string.Equals(match.Status.ToString(), "Rejected", StringComparison.OrdinalIgnoreCase);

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
        if (string.IsNullOrWhiteSpace(explanationCode))
            return null;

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

    private string InvoiceCandidateStatusText(DocumentInvoiceCandidateStatus status)
    {
        var key = $"Documents.InvoiceCandidate.Status.{status}";
        var text = LanguageService.T(key);
        return string.Equals(text, key, StringComparison.Ordinal) ? status.ToString() : text;
    }

    private string InvoiceCandidateReasonText(string reasonCode)
    {
        var key = $"Documents.InvoiceCandidate.Reason.{reasonCode}";
        var text = LanguageService.T(key);
        return string.Equals(text, key, StringComparison.Ordinal) ? reasonCode : text;
    }

    private string PartyErrorText(ApiErrorResponse error) => error.Status == (int)HttpStatusCode.Conflict
        ? LanguageService.T("documents.extraction_concurrency_conflict")
        : string.Join(Environment.NewLine,
            error.Errors is { Count: > 0 }
                ? error.Errors.Select(e => LanguageService.T(e.Code ?? "Documents.Review.RequestFailed", e.State ?? new { }))
                : [LanguageService.T(error.Error ?? "Documents.Review.RequestFailed")]);

    private async Task<T?> SendAsync<T>(string endpoint, HttpMethod method, object? body = null, IReadOnlyDictionary<string, string?>? query = null, CancellationToken cancellationToken = default)
    {
        await requestLock.WaitAsync(cancellationToken);
        try
        {
            requestEndpoint = endpoint;
            requestError = null;
            var response = await CqrsDataProvider.SendAsync<T>(endpoint, method, body, query, cancellationToken);
            if (requestError is { } error)
                throw new OptionalWorkflowRequestException(error);

            return response;
        }
        finally
        {
            requestEndpoint = null;
            requestError = null;
            requestLock.Release();
        }
    }

    /// <summary>Wraps an API error captured during optional workflow requests.</summary>
    public sealed class OptionalWorkflowRequestException(ApiErrorResponse error) : Exception
    {
        /// <summary>Structured backend request error.</summary>
        public ApiErrorResponse Error { get; } = error;
    }
}
