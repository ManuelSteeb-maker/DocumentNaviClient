using DocumentNavi.Services.Crm;
using Microsoft.AspNetCore.Components;
using DocumentNavi.Models.Crm;

namespace DocumentNavi.Components.Pages.Crm.DocumentAi;

/// <summary>Decision card for an AI-proposed document category: accept (with edits), merge into an existing category, or discard.</summary>
public partial class AiCategoryProposalCard
{
    private const decimal DefaultAutoApproveConfidence = 0.85m;

    private AiCategoryProposalDto? initializedProposal;
    private AiCategoryProposalDecision decision = AiCategoryProposalDecision.Accept;
    private DocumentCategoryEditModel acceptModel = new();
    private Guid? mergeIntoCategoryId;
    private bool reanalyzeAffectedDocuments;
    private bool isSubmitting;
    private bool isJobPanelVisible;
    private Guid? reanalyzeJobId;
    private string? serverError;
    private List<string> validationErrors = [];
    private IReadOnlyList<ReadPrebuiltDocumentModelDto> prebuiltModels = [];

    /// <summary>The AI-proposed category to decide on.</summary>
    [Parameter, EditorRequired]
    public AiCategoryProposalDto Proposal { get; set; } = default!;

    /// <summary>Raised after a decision was resolved successfully so the host can refresh tree and queue.</summary>
    [Parameter]
    public EventCallback OnResolved { get; set; }

    /// <summary>Raised when the admin closes the card with "Later".</summary>
    [Parameter]
    public EventCallback OnLater { get; set; }

    [Inject]
    private IAiCategoryProposalClient ProposalClient { get; set; } = default!;

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        try
        {
            prebuiltModels = await ProposalClient.GetPrebuiltModelsAsync() ?? [];
        }
        catch (Exception)
        {
            prebuiltModels = [];
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (ReferenceEquals(initializedProposal, Proposal))
        {
            return;
        }

        initializedProposal = Proposal;
        decision = AiCategoryProposalDecision.Accept;
        acceptModel = new DocumentCategoryEditModel
        {
            Key = Proposal.Key,
            Name = Proposal.Name,
            IsActive = true,
            AutoApproveConfidence = DefaultAutoApproveConfidence
        };
        mergeIntoCategoryId = Proposal.SimilarCategories
            .OrderByDescending(s => s.Score)
            .Select(s => (Guid?)s.Id)
            .FirstOrDefault();
        reanalyzeAffectedDocuments = false;
        isJobPanelVisible = false;
        reanalyzeJobId = null;
        validationErrors = [];
        serverError = null;
    }

    private async Task SubmitAsync()
    {
        validationErrors = AiCategoryProposalRequestMapper
            .Validate(Proposal, decision, acceptModel, mergeIntoCategoryId)
            .Select(r => r.ErrorMessage ?? string.Empty)
            .ToList();
        if (validationErrors.Count > 0)
        {
            return;
        }

        var request = AiCategoryProposalRequestMapper.Map(
            Proposal, decision, acceptModel, mergeIntoCategoryId, reanalyzeAffectedDocuments);

        isSubmitting = true;
        serverError = null;
        try
        {
            if (reanalyzeAffectedDocuments)
            {
                request.JobId = Guid.NewGuid();
                reanalyzeJobId = request.JobId;
                isJobPanelVisible = true;
                StateHasChanged();
                await Task.Yield();
            }

            await ProposalClient.ResolveAsync(request);
            await OnResolved.InvokeAsync();
        }
        catch (Exception)
        {
            isJobPanelVisible = false;
            serverError = LanguageService.T("AiCategoryProposal.Error.Submit");
        }
        finally
        {
            isSubmitting = false;
        }
    }

    private string FormatDecision(AiCategoryProposalDecision value) => LanguageService.T($"AiCategoryProposal.Decision.{value}");

    private string FormatDocumentType(DocumentType value) => LanguageService.T($"Documents.Type.{value}");

    private string FormatMergeTarget(SimilarCategoryDto category) => $"{category.Name} ({category.Score:0.00})";

    private Task LaterAsync() => OnLater.InvokeAsync();
}
