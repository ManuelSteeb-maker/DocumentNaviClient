using Bunit;
using DocumentNavi.Services.Crm;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Razor.Cqrs;
using DocumentNavi.Components.Pages.Crm;
using DocumentNavi.Models.Crm;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;

/// <summary>Quick-view regression tests; versioned editing and decision coverage lives in DocumentReviewTests.</summary>
public sealed class DocumentExtractionSectionRazorTests
{
    /// <summary>Every approval state retains a read-only summary.</summary>
    [Theory]
    [InlineData(DocumentApprovalStatus.Pending)]
    [InlineData(DocumentApprovalStatus.Approved)]
    [InlineData(DocumentApprovalStatus.Rejected)]
    public async Task QuickView_LoadsExtraction(DocumentApprovalStatus status)
    {
        var id = Guid.NewGuid();
        var provider = new Mock<ICqrsDataProvider>();
        provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>($"api/Documents/{id}/extraction",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(new ReadDocumentExtractionDto
            {
                DocumentId = id,
                ApprovalStatus = status,
                Fields = [new() { Id = Guid.NewGuid(), FieldKey = "Iban", Value = "DE89370400440532013000" }]
            });
        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(provider.Object));
        var section = context.Render<DocumentExtractionSection>(p => p.Add(c => c.DocumentId, id));
        Assert.Contains("DE89370400440532013000", section.Markup);
        Assert.Empty(section.FindAll("input, textarea, select"));
        Assert.DoesNotContain("Documents.Extraction.Approve", section.Markup);
        provider.Verify(p => p.SendAsync<ReadDocumentExtractionDto>(It.IsAny<string>(), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Failed processing retains its explicit failure feedback while displaying the quick view.</summary>
    [Fact]
    public async Task FailedProcessing_ShowsFailureAlert()
    {
        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(Mock.Of<ICqrsDataProvider>()));
        var section = context.Render<DocumentExtractionSection>(p => p.Add(c => c.DocumentId, Guid.NewGuid())
            .Add(c => c.ProcessingStatus, DocumentProcessingStatus.Failed));
        Assert.Contains(context.Services.GetRequiredService<Razor.Services.LanguageService>().T("Documents.Processing.Failed"), section.Markup);
    }

    /// <summary>A missing extraction displays the existing empty-state message.</summary>
    [Fact]
    public async Task MissingExtraction_ShowsEmptyFeedback()
    {
        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(Mock.Of<ICqrsDataProvider>()));
        var section = context.Render<DocumentExtractionSection>(p => p.Add(c => c.DocumentId, Guid.NewGuid()));
        Assert.Contains(context.Services.GetRequiredService<Razor.Services.LanguageService>().T("Documents.Extraction.Empty"), section.Markup);
    }

    /// <summary>Loading failures do not expose backend exception details.</summary>
    [Fact]
    public async Task LoadFailure_ShowsLocalizedError()
    {
        var provider = new Mock<ICqrsDataProvider>();
        provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>(It.IsAny<string>(), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("RAW ERROR"));
        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(provider.Object));
        var section = context.Render<DocumentExtractionSection>(p => p.Add(c => c.DocumentId, Guid.NewGuid()));
        Assert.Contains(context.Services.GetRequiredService<Razor.Services.LanguageService>().T("Documents.Extraction.LoadError"), section.Markup);
        Assert.DoesNotContain("RAW ERROR", section.Markup);
    }

    /// <summary>A matching open proposal shows a read-only hint.</summary>
    [Fact]
    public async Task MatchingProposal_ShowsReadOnlyHint()
    {
        var id = Guid.NewGuid();
        var provider = new Mock<ICqrsDataProvider>();
        provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>($"api/Documents/{id}/extraction",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(new ReadDocumentExtractionDto
            {
                DocumentId = id,
                SuggestedCategoryName = "Proposed Invoice"
            });
        var proposals = new Mock<IAiCategoryProposalClient>();
        proposals.Setup(c => c.GetOpenProposalsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(
            [new AiCategoryProposalDto { Id = Guid.NewGuid(), Name = "proposed invoice", AffectedDocumentCount = 3 }]);
        await using var context = await DocumentsRazorTests.CreateContext("admin", services =>
        {
            services.AddSingleton(provider.Object);
            services.AddSingleton(proposals.Object);
        });
        var section = context.Render<DocumentExtractionSection>(p => p.Add(c => c.DocumentId, id));
        Assert.Contains("Documents.Extraction.ProposalHint", section.Markup);
        Assert.Empty(section.FindAll("button[type=submit], input, select, textarea"));
    }

    /// <summary>A failing proposal lookup never blocks the quick view.</summary>
    [Fact]
    public async Task ProposalLookupFailure_KeepsQuickView()
    {
        var id = Guid.NewGuid();
        var provider = new Mock<ICqrsDataProvider>();
        provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>($"api/Documents/{id}/extraction",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(new ReadDocumentExtractionDto
            {
                DocumentId = id,
                SuggestedCategoryName = "Proposed Invoice"
            });
        var proposals = new Mock<IAiCategoryProposalClient>();
        proposals.Setup(c => c.GetOpenProposalsAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        await using var context = await DocumentsRazorTests.CreateContext("admin", services =>
        {
            services.AddSingleton(provider.Object);
            services.AddSingleton(proposals.Object);
        });
        var section = context.Render<DocumentExtractionSection>(p => p.Add(c => c.DocumentId, id));
        Assert.DoesNotContain("Documents.Extraction.ProposalHint", section.Markup);
    }

    /// <summary>Switching documents reloads the extraction, and reading never raises mutation notifications.</summary>
    [Fact]
    public async Task ChangingDocument_ReloadsWithoutMutationNotification()
    {
        var provider = new Mock<ICqrsDataProvider>();
        provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>(It.IsAny<string>(), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync(new ReadDocumentExtractionDto());
        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(provider.Object));
        var changes = 0;
        var section = context.Render<DocumentExtractionSection>(p => p.Add(c => c.DocumentId, Guid.NewGuid())
            .Add(c => c.OnChanged, () => changes++));
        section.Render(p => p.Add(c => c.DocumentId, Guid.NewGuid()));
        Assert.Equal(0, changes);
        provider.Verify(p => p.SendAsync<ReadDocumentExtractionDto>(It.IsAny<string>(), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
