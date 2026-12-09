using DocumentNavi.Services.Crm;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Razor.Components.GenericGrid;
using Razor.Cqrs;
using DocumentNavi.Models.Crm;

namespace DocumentNavi.Components.Pages.Crm.DocumentAi.Administration;

/// <summary>Admin management of document categories, including bulk approval of AI-suggested categories.</summary>
public partial class DocumentCategory
{
    private int _listVersion;
    private bool isReviewing;
    private IReadOnlyList<ReadDocumentCategoryDto> selectedCategories = [];
    private IReadOnlyCollection<GridDropdownFilterDefinition> DropdownFilters = [];

    [Inject]
    private ICqrsDataProvider CqrsDataProvider { get; set; } = default!;

    [Inject]
    private IAiCategoryProposalClient ProposalClient { get; set; } = default!;

    private IReadOnlyList<AiCategoryProposalDto> proposals = [];
    private string? proposalsError;

    private bool CanManageCategories { get; set; }

    private bool CanReviewSelection => CanManageCategories && selectedCategories.Count > 0;

    /// <summary>Refreshes localized text and user state when they change.</summary>
    protected override async Task OnInitializedAsync()
    {
        CanManageCategories = CurrentUser.IsAuthenticated && await CurrentUser.IsInRole("admin");
        LanguageService.OnChange += RefreshPage;
        CurrentUser.OnChange += RefreshPage;

        DropdownFilters =
        [
            new()
            {
                ColumnName = nameof(ReadDocumentCategoryDto.ModelId),
                ApiEndpoint = "api/PrebuiltDocumentModel",
                DisplayProperty = "ModelId",
                ValueProperty = "ModelId",
                FilterKey = "modelId"
            }
        ];

        if (CanManageCategories)
        {
            await LoadProposalsAsync();
        }
    }

    private void RefreshPage() => _ = InvokeAsync(StateHasChanged);

    private async Task LoadProposalsAsync()
    {
        try
        {
            proposals = await ProposalClient.GetOpenProposalsAsync();
            proposalsError = null;
        }
        catch (Exception)
        {
            proposals = [];
            proposalsError = LanguageService.T("DocumentCategory.Proposals.LoadError");
        }
    }

    private async Task OnProposalResolvedAsync()
    {
        await LoadProposalsAsync();
        _listVersion++;
    }

    private static string GetProposalRenderKey(AiCategoryProposalDto proposal, int index)
    {
        return proposal.Id != Guid.Empty
            ? proposal.Id.ToString()
            : $"{proposal.Key}|{proposal.Name}|{index}";
    }

    private void DismissProposalEntry(AiCategoryProposalDto proposal)
    {
        proposals = proposals.Where(p => !ReferenceEquals(p, proposal)).ToList();
    }

    private void DismissProposal(Guid proposalId)
    {
        if (proposalId == Guid.Empty)
        {
            return;
        }

        proposals = proposals.Where(p => p.Id != proposalId).ToList();
    }

    private async Task ApproveSelectedAsync()
    {
        if (!CanReviewSelection)
        {
            return;
        }

        var ids = selectedCategories.Where(c => c.IsAiSuggested).Select(c => c.Id).ToList();
        if (ids.Count == 0)
        {
            return;
        }

        isReviewing = true;
        try
        {
            await CqrsDataProvider.SendAsync<object>(
                "api/DocumentCategory/bulk-approve",
                HttpMethod.Post,
                body: new { Ids = ids });

            selectedCategories = [];
            _listVersion++;
        }
        finally
        {
            isReviewing = false;
        }
    }

    private async Task RejectSelectedAsync()
    {
        if (!CanReviewSelection)
        {
            return;
        }

        isReviewing = true;
        try
        {
            foreach (var category in selectedCategories.Where(c => c.IsAiSuggested).ToList())
            {
                await CqrsDataProvider.SendAsync<object>(
                    $"api/DocumentCategory/{category.Id}",
                    HttpMethod.Put,
                    body: new UpdateDocumentCategoryDto { ApprovalStatus = DocumentApprovalStatus.Rejected });
            }

            selectedCategories = [];
            _listVersion++;
        }
        finally
        {
            isReviewing = false;
        }
    }

    /// <summary>Detaches subscriptions when the page is closed.</summary>
    public void Dispose()
    {
        LanguageService.OnChange -= RefreshPage;
        CurrentUser.OnChange -= RefreshPage;
    }
}
