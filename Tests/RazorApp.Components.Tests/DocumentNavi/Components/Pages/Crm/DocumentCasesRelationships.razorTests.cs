using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Razor.Components.DocumentViewer;
using Razor.Components.HighlightedTextView;
using Razor.Cqrs;
using Razor.Grid;
using Razor.Services;
using System.Reflection;
using DocumentNavi.Components.Pages.Crm.DocumentAi;
using DocumentNavi.Models.Crm;
using DocumentNavi.Models.Crm.DocumentExtraction;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;

/// <summary>Component tests for the dedicated optional cases and relationships page.</summary>
public sealed class DocumentCasesRelationshipsRazorTests
{
    /// <summary>Verifies route and role metadata for admin-only access.</summary>
    [Fact]
    public void Metadata_AdminRouteAndRoleAreConfigured()
    {
        var authorize = typeof(DocumentCasesRelationships).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorize);
        Assert.Equal("admin", authorize!.Roles);

        var routes = typeof(DocumentCasesRelationships).GetCustomAttributes<RouteAttribute>().Select(r => r.Template).ToArray();
        Assert.Contains("/crm/documents/cases-relationships", routes);
        Assert.Contains("/crm/documents/cases-relationships/{DocumentId:guid}", routes);
    }

    /// <summary>Verifies non-admin users see authorization feedback.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("viewer")]
    public async Task Authorization_WithoutAdmin_ShowsDeniedAlert(string? role)
    {
        await using var context = await DocumentsRazorTests.CreateContext(role);

        var page = context.Render<DocumentCasesRelationships>();

        Assert.Contains(Translate(context, "Documents.Error.Authorization"), page.Markup);
    }

    /// <summary>Verifies search and selection load relationship/record context and UI09 route keeps selected id.</summary>
    [Fact]
    public async Task SearchAndSelect_LoadsRelationshipsAndRecords()
    {
        var documentId = Guid.NewGuid();
        var cqrs = new Mock<ICqrsDataProvider>();

        cqrs.Setup(p => p.SendAsync<GridResponse<DocumentMetadata>>(
                "api/Documents",
                HttpMethod.Get,
                null,
                It.Is<IReadOnlyDictionary<string, string?>>(q => q.ContainsKey("globalFilter") && q["approvalStatus"] == DocumentApprovalStatus.Approved.ToString()),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GridResponse<DocumentMetadata>
            {
                Items = [new DocumentMetadata { Id = documentId, Title = "Case Candidate" }],
                Total = 1,
                TotalPages = 1
            });

        cqrs.Setup(p => p.SendAsync<List<DocumentReview.ReadDocumentRelationshipDto>>(
                $"api/DocumentRelationships/endpoint/{(int)DocumentReview.DocumentRelationshipEndpointKind.Document}/{documentId}",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new DocumentReview.ReadDocumentRelationshipDto
                {
                    Id = Guid.NewGuid(),
                    Kind = DocumentReview.DocumentRelationshipKind.References,
                    Status = DocumentReview.DocumentRelationshipStatus.Proposed,
                    SourceEntityKind = DocumentReview.DocumentRelationshipEndpointKind.Document,
                    SourceEntityId = documentId,
                    TargetEntityKind = DocumentReview.DocumentRelationshipEndpointKind.Case,
                    TargetEntityId = Guid.NewGuid(),
                    RowVersion = Guid.NewGuid(),
                    ReviewEvents = []
                }
            ]);

        cqrs.Setup(p => p.SendAsync<List<DocumentReview.ReadDocumentRelatedRecordDto>>(
                $"api/DocumentRelationships/documents/{documentId}/records",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new DocumentReview.ReadDocumentRelatedRecordDto
                {
                    Id = Guid.NewGuid(),
                    DocumentId = documentId,
                    Kind = DocumentReview.DocumentRecordKind.Reminder,
                    Status = DocumentReview.DocumentRecordStatus.Proposed,
                    Direction = DocumentReview.DocumentRecordDirection.Outgoing,
                    RowVersion = Guid.NewGuid(),
                    ReviewEvents = []
                }
            ]);

        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        var page = context.Render<DocumentCasesRelationships>();

        var setSearch = typeof(DocumentCasesRelationships).GetMethod("OnSearchTextChanged", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)setSearch.Invoke(page.Instance, ["case"])!);

        var search = typeof(DocumentCasesRelationships).GetMethod("SearchDocumentsAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)search.Invoke(page.Instance, null)!);

        Assert.Contains("Case Candidate", page.Markup);

        var select = typeof(DocumentCasesRelationships).GetMethod("SelectDocumentAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)select.Invoke(page.Instance, [documentId])!);

        Assert.Equal(documentId, page.Instance.DocumentId);
        Assert.Contains("Case Candidate", page.Markup);

        cqrs.Verify(p => p.SendAsync<List<DocumentReview.ReadDocumentRelationshipDto>>(
            $"api/DocumentRelationships/endpoint/{(int)DocumentReview.DocumentRelationshipEndpointKind.Document}/{documentId}",
            HttpMethod.Get,
            null,
            null,
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        cqrs.Verify(p => p.SendAsync<List<DocumentReview.ReadDocumentRelatedRecordDto>>(
            $"api/DocumentRelationships/documents/{documentId}/records",
            HttpMethod.Get,
            null,
            null,
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    /// <summary>Verifies payment evidence and allocation details render for selected payment context.</summary>
    [Fact]
    public async Task PaymentWorkflow_LoadsEvidenceAndAllocationsForSelectedDocument()
    {
        var documentId = Guid.NewGuid();
        var paymentId = Guid.NewGuid();
        var allocationId = Guid.NewGuid();
        var cqrs = new Mock<ICqrsDataProvider>();

        cqrs.Setup(p => p.SendAsync<GridResponse<DocumentMetadata>>(
                "api/Documents",
                HttpMethod.Get,
                null,
                It.Is<IReadOnlyDictionary<string, string?>>(q => q.ContainsKey("globalFilter") && q["approvalStatus"] == DocumentApprovalStatus.Approved.ToString()),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GridResponse<DocumentMetadata>
            {
                Items = [new DocumentMetadata { Id = documentId, Title = "Payment Case" }],
                Total = 1,
                TotalPages = 1
            });

        cqrs.Setup(p => p.SendAsync<List<DocumentReview.ReadDocumentRelationshipDto>>(
                $"api/DocumentRelationships/endpoint/{(int)DocumentReview.DocumentRelationshipEndpointKind.Document}/{documentId}",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new DocumentReview.ReadDocumentRelationshipDto
                {
                    Id = Guid.NewGuid(),
                    Kind = DocumentReview.DocumentRelationshipKind.Supports,
                    Status = DocumentReview.DocumentRelationshipStatus.Confirmed,
                    SourceEntityKind = DocumentReview.DocumentRelationshipEndpointKind.Document,
                    SourceEntityId = documentId,
                    TargetEntityKind = DocumentReview.DocumentRelationshipEndpointKind.Payment,
                    TargetEntityId = paymentId,
                    RowVersion = Guid.NewGuid(),
                    ReviewEvents = []
                }
            ]);

        cqrs.Setup(p => p.SendAsync<List<DocumentReview.ReadDocumentRelatedRecordDto>>(
                $"api/DocumentRelationships/documents/{documentId}/records",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        cqrs.Setup(p => p.SendAsync<object>($"api/DocumentPayments/{paymentId}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new
            {
                Id = paymentId,
                DocumentId = documentId,
                Amount = 1190m,
                Currency = "EUR",
                ReconciliationStatus = "Proposed",
                ReasonCodes = new[] { "manual_review_required" },
                BankEvidence = new { Provider = "bank", ExternalReference = "SEPA-1", AccountIbanMasked = "DE**1234" },
                RowVersion = Guid.NewGuid(),
                Allocations = Array.Empty<object>()
            });

        cqrs.Setup(p => p.SendAsync<List<object>>($"api/DocumentPayments/{paymentId}/allocations", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new
                {
                    Id = allocationId,
                    PaymentId = paymentId,
                    InvoiceCandidateId = Guid.NewGuid(),
                    Status = "Proposed",
                    Amount = 800m,
                    PaymentCurrency = "EUR",
                    InvoiceCurrency = "EUR",
                    IsCurrencyMismatch = false,
                    IsOverpayment = false,
                    ReasonCodes = new[] { "split_allocation" },
                    RowVersion = Guid.NewGuid(),
                    ReviewEvents = Array.Empty<object>()
                }
            ]);

        cqrs.Setup(p => p.SendAsync<object>($"api/DocumentPayments/allocations/{allocationId}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new
            {
                Id = allocationId,
                PaymentId = paymentId,
                InvoiceCandidateId = Guid.NewGuid(),
                Status = "Proposed",
                Amount = 800m,
                PaymentCurrency = "EUR",
                InvoiceCurrency = "EUR",
                IsCurrencyMismatch = false,
                IsOverpayment = false,
                ReasonCodes = new[] { "split_allocation" },
                RowVersion = Guid.NewGuid(),
                ReviewEvents = Array.Empty<object>()
            });

        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        var page = context.Render<DocumentCasesRelationships>();

        var setSearch = typeof(DocumentCasesRelationships).GetMethod("OnSearchTextChanged", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)setSearch.Invoke(page.Instance, ["payment"])!);

        var search = typeof(DocumentCasesRelationships).GetMethod("SearchDocumentsAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)search.Invoke(page.Instance, null)!);

        var select = typeof(DocumentCasesRelationships).GetMethod("SelectDocumentAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)select.Invoke(page.Instance, [documentId])!);

        Assert.Contains(Translate(context, "Documents.Review.PaymentAllocations"), page.Markup);
        Assert.Contains(Translate(context, "Documents.Review.PaymentAllocations.Actions.ProposeAllocation"), page.Markup);
        Assert.Contains(Translate(context, "Documents.Review.PaymentAllocations.Actions.LoadPayment"), page.Markup);
    }

    /// <summary>Verifies review page removes secondary workflow handoff tabs to keep the review surface focused.</summary>
    [Fact]
    public async Task ReviewPage_RemovesSecondaryWorkflowTabs()
    {
        var fixture = await DocumentReviewTestsFixture();
        await using var context = fixture.Context;
        var page = context.Render<DocumentReview>(p => p.Add(c => c.DocumentId, fixture.Extraction.DocumentId));

        Assert.DoesNotContain("Documents.OptionalWorkflow.OptionalFlow", page.Markup);
        Assert.DoesNotContain("Documents.Review.PaymentAllocations", page.Markup);
        Assert.DoesNotContain("Documents.Relationships.Title", page.Markup);
        Assert.DoesNotContain($"/crm/documents/cases-relationships/{fixture.Extraction.DocumentId}", page.Markup);
    }

    private static async Task<(BunitContext Context, Mock<ICqrsDataProvider> Provider, ReadDocumentExtractionDto Extraction)> DocumentReviewTestsFixture()
    {
        var extraction = new ReadDocumentExtractionDto
        {
            DocumentId = Guid.NewGuid(),
            CategoryId = Guid.NewGuid(),
            RowVersion = Guid.NewGuid(),
            ApprovalStatus = DocumentApprovalStatus.Pending,
            AnalysisContent = "text",
            Fields = [new ReadDocumentExtractedFieldDto { Id = Guid.NewGuid(), FieldKey = "Total", Value = "1", LabelKey = "Invoice.Total" }]
        };

        var provider = new Mock<ICqrsDataProvider>();
        provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(extraction);
        provider.Setup(p => p.SendAsync<Razor.Grid.GridResponse<ReadDocumentCategoryDto>>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Razor.Grid.GridResponse<ReadDocumentCategoryDto> { Items = [new ReadDocumentCategoryDto { Id = extraction.CategoryId!.Value, Name = "Invoice", IsActive = true }], Total = 1, TotalPages = 1 });
        provider.Setup(p => p.SendAsync<DocumentReviewQueueResponse>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DocumentReviewQueueResponse
            {
                Items = new() { Items = [new() { DocumentId = extraction.DocumentId, Title = "invoice", ContentType = "application/pdf" }], Total = 1, TotalPages = 1 },
                FacetCounts = new() { ["Pending"] = 1 }
            });
        provider.Setup(p => p.SendAsync<DocumentReviewNeighbours>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DocumentReviewNeighbours { Position = 1, Total = 1 });
        provider.Setup(p => p.SendAsync<List<ReadDocumentExtractionReviewEventDto>>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        provider.Setup(p => p.SendAsync<List<ReadDocumentPartyMatchDto>>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        provider.Setup(p => p.SendAsync<ReadDocumentPartyMatchesResultDto>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(new ReadDocumentPartyMatchesResultDto { DocumentId = extraction.DocumentId, RowVersion = "row-v-cases", Matches = [] });
        provider.Setup(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        provider.Setup(p => p.SendAsync<List<DocumentReview.ReadDocumentRelationshipDto>>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        provider.Setup(p => p.SendAsync<List<DocumentReview.ReadDocumentRelatedRecordDto>>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(provider.Object));
        context.ComponentFactories.AddStub<DocumentViewer>();
        context.ComponentFactories.AddStub<HighlightedTextView>();
        return (context, provider, extraction);
    }

    private static string Translate(BunitContext context, string key) =>
        context.Services.GetRequiredService<LanguageService>().T(key);
}
