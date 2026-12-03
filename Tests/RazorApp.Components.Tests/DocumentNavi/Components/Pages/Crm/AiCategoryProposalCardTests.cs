using Bunit;
using DocumentNavi.Services.Crm;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using DocumentNavi.Components.Pages.Crm.DocumentAi;
using DocumentNavi.Models.Crm;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;

/// <summary>Regression tests for the AI category proposal decision card: model selection, affected-document link and reanalysis job registration.</summary>
public sealed class AiCategoryProposalCardTests
{
    /// <summary>Creates an admin context whose proposal client returns the given prebuilt models.</summary>
    /// <param name="models">Prebuilt models returned by the client.</param>
    /// <returns>The bUnit context and the proposal client mock.</returns>
    private static async Task<(BunitContext Context, Mock<IAiCategoryProposalClient> Client)> CreateContextAsync(
        IReadOnlyList<ReadPrebuiltDocumentModelDto> models)
    {
        var client = new Mock<IAiCategoryProposalClient>();
        client.Setup(c => c.GetPrebuiltModelsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(models);
        client.Setup(c => c.ResolveAsync(It.IsAny<ResolveAiCategoryProposalDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ResolveAiCategoryProposalResultDto());
        var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(client.Object));
        return (context, client);
    }

    /// <summary>Creates a proposal without similar categories for rendering.</summary>
    /// <returns>A proposal DTO.</returns>
    private static AiCategoryProposalDto CreateProposal() =>
        new() { Id = Guid.NewGuid(), Name = "Proposed", Key = "PROPOSED", SimilarCategories = [] };

    /// <summary>The accept form loads prebuilt models from the client and renders the model selector.</summary>
    [Fact]
    public async Task PrebuiltModels_AreLoadedAndSelectorRendered()
    {
        var proposal = CreateProposal();
        var models = new List<ReadPrebuiltDocumentModelDto>
        {
            new() { Id = Guid.NewGuid(), ModelId = "active-model", IsActive = true },
            new() { Id = Guid.NewGuid(), ModelId = "inactive-model", IsActive = false }
        };
        var (context, client) = await CreateContextAsync(models);
        await using var _ = context;

        var card = context.Render<AiCategoryProposalCard>(p => p.Add(c => c.Proposal, proposal));

        client.Verify(c => c.GetPrebuiltModelsAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.NotEmpty(card.FindComponents<MudBlazor.MudSelect<Guid?>>());
    }

    /// <summary>The affected-document link filters the Documents page by the proposal category.</summary>
    [Fact]
    public async Task AffectedDocuments_LinksToDocumentsFilteredByProposal()
    {
        var proposal = CreateProposal();
        var (context, _) = await CreateContextAsync([]);
        await using var _ = context;

        var card = context.Render<AiCategoryProposalCard>(p => p.Add(c => c.Proposal, proposal));

        Assert.Contains($"/crm/documents?categoryKey={proposal.Id}", card.Markup);
    }

    /// <summary>Reanalysis sends a generated job ID with the resolve request.</summary>
    [Fact]
    public async Task Reanalyze_SendsGeneratedJobIdWithResolveRequest()
    {
        var proposal = CreateProposal();
        var (context, client) = await CreateContextAsync([]);
        await using var _ = context;
        var card = context.Render<AiCategoryProposalCard>(p => p.Add(c => c.Proposal, proposal));

        card.Find("input[type=checkbox]").Change(true);
        await SubmitAsync(card, context);

        client.Verify(c => c.ResolveAsync(
            It.Is<ResolveAiCategoryProposalDto>(r => r.ReanalyzeAffectedDocuments && r.JobId != null && r.JobId != Guid.Empty),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Without reanalysis no job ID is sent.</summary>
    [Fact]
    public async Task WithoutReanalyze_NoJobIdIsSent()
    {
        var proposal = CreateProposal();
        var (context, client) = await CreateContextAsync([]);
        await using var _ = context;
        var card = context.Render<AiCategoryProposalCard>(p => p.Add(c => c.Proposal, proposal));

        await SubmitAsync(card, context);

        client.Verify(c => c.ResolveAsync(
            It.Is<ResolveAiCategoryProposalDto>(r => !r.ReanalyzeAffectedDocuments && r.JobId == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Clicks the submit button of the decision card, identified by its localized label.</summary>
    /// <param name="card">Rendered card.</param>
    /// <param name="context">Test context providing the localization service.</param>
    private static async Task SubmitAsync(IRenderedComponent<AiCategoryProposalCard> card, BunitContext context)
    {
        var label = context.Services.GetRequiredService<Razor.Services.LanguageService>().T("AiCategoryProposal.Submit");
        var submit = card.FindAll("button").Single(b => b.TextContent.Contains(label));
        await submit.ClickAsync(new());
    }
}
