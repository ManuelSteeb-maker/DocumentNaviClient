using DocumentNavi.Services.Crm;
using Microsoft.AspNetCore.Components;
using Razor.Cqrs;
using DocumentNavi.Models.Crm;

namespace DocumentNavi.Components.Pages.Crm;

/// <summary>Read-only extraction quick view; all versioned edits and decisions belong in DocumentReview.</summary>
public partial class DocumentExtractionSection
{
    private ReadDocumentExtractionDto? extraction;
    private bool isLoading;
    private string? errorMessage;
    private Guid loadedDocumentId;
    private DocumentProcessingStatus loadedStatus;
    private AiCategoryProposalDto? proposal;

    /// <summary>Identifier of the document whose extraction is summarized.</summary>
    [Parameter, EditorRequired]
    public Guid DocumentId { get; set; }
    /// <summary>Processing status used for failure feedback.</summary>
    [Parameter]
    public DocumentProcessingStatus ProcessingStatus { get; set; }
    /// <summary>Retained for callers of the quick-view section; summary loading never raises mutation notifications.</summary>
    [Parameter]
    public EventCallback OnChanged { get; set; }
    [Inject] private ICqrsDataProvider CqrsDataProvider { get; set; } = default!;
    [Inject] private IAiCategoryProposalClient ProposalClient { get; set; } = default!;

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (loadedDocumentId == DocumentId && loadedStatus == ProcessingStatus && extraction is not null) return;
        isLoading = true; errorMessage = null;
        try
        {
            extraction = await CqrsDataProvider.SendAsync<ReadDocumentExtractionDto>($"api/Documents/{DocumentId}/extraction", HttpMethod.Get);
            loadedDocumentId = DocumentId;
            loadedStatus = ProcessingStatus;
            await LoadProposalAsync();
        }
        catch (Exception) { errorMessage = LanguageService.T("Documents.Extraction.LoadError"); }
        finally { isLoading = false; }
    }

    /// <summary>Shows a read-only hint when an open proposal matches the suggested category; a failed proposal lookup is ignored.</summary>
    private async Task LoadProposalAsync()
    {
        proposal = null;
        var suggested = extraction?.SuggestedCategoryName;
        if (string.IsNullOrWhiteSpace(suggested)) return;
        try
        {
            var proposals = await ProposalClient.GetOpenProposalsAsync();
            proposal = proposals.FirstOrDefault(p => string.Equals(p.Name, suggested, StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception) { proposal = null; }
    }
}
