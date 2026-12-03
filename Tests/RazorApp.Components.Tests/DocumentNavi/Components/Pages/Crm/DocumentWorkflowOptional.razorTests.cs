using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Razor.Cqrs;
using Razor.Grid;
using Razor.Http;
using Razor.Services;
using System.Reflection;
using DocumentNavi.Models.Crm;
using DocumentWorkflowOptionalPage = global::DocumentNavi.Components.Pages.Crm.DocumentAi.DocumentWorkflowOptional;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;

/// <summary>Component tests for the optional downstream party/invoice workflow page.</summary>
public sealed class DocumentWorkflowOptionalRazorTests
{
    /// <summary>Verifies route and role constraints for admin-only optional workflow access.</summary>
    [Fact]
    public void Metadata_AdminRouteAndRoleAreConfigured()
    {
        var authorize = typeof(DocumentWorkflowOptionalPage).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorize);
        Assert.Equal("admin", authorize!.Roles);

        var routes = typeof(DocumentWorkflowOptionalPage).GetCustomAttributes<RouteAttribute>().Select(r => r.Template).ToArray();
        Assert.Contains("/crm/documents/optional-workflow", routes);
        Assert.Contains("/crm/documents/optional-workflow/{DocumentId:guid}", routes);
    }

    /// <summary>Verifies non-admin users see authorization feedback.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("viewer")]
    public async Task Authorization_WithoutAdmin_ShowsDeniedAlert(string? role)
    {
        await using var context = await DocumentsRazorTests.CreateContext(role);

        var page = context.Render<DocumentWorkflowOptionalPage>();

        Assert.Contains(Translate(context, "Documents.Error.Authorization"), page.Markup);
    }

    /// <summary>Verifies optional workflow reloads accepted extraction, party matches, and invoice candidates for the requested document.</summary>
    [Fact]
    public async Task LoadWorkflow_LoadsAcceptedExtractionPartiesAndCandidates()
    {
        var documentId = Guid.NewGuid();
        var cqrs = new Mock<ICqrsDataProvider>();

        cqrs.Setup(p => p.SendAsync<ReadDocumentExtractionDto>(
                $"api/Documents/{documentId}/extraction?target=Accepted",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadDocumentExtractionDto
            {
                DocumentId = documentId,
                IsAccepted = true,
                ApprovalStatus = DocumentApprovalStatus.Approved,
                RunNumber = 7,
                SourceContentVersion = "acc-v7",
                Provider = "provider",
                ModelId = "model"
            });

        cqrs.Setup(p => p.SendAsync<ReadDocumentPartyMatchesResultDto>(
                $"api/DocumentParties/document/{documentId}",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadDocumentPartyMatchesResultDto
            {
                DocumentId = documentId,
                RowVersion = "row-v1",
                Matches = []
            });

        cqrs.Setup(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>(
                $"api/DocumentInvoiceCandidates/document/{documentId}",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        var page = context.Render<DocumentWorkflowOptionalPage>(p => p.Add(c => c.DocumentId, documentId));

        var loadMethod = typeof(DocumentWorkflowOptionalPage).GetMethod("LoadWorkflowAsync", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(loadMethod);

        await page.InvokeAsync(() => (Task)loadMethod!.Invoke(page.Instance, null)!);

        cqrs.Verify(p => p.SendAsync<ReadDocumentExtractionDto>($"api/Documents/{documentId}/extraction?target=Accepted", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        cqrs.Verify(p => p.SendAsync<ReadDocumentPartyMatchesResultDto>($"api/DocumentParties/document/{documentId}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        cqrs.Verify(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>($"api/DocumentInvoiceCandidates/document/{documentId}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    /// <summary>Verifies name search returns only accepted documents with either party or invoice proposals and allows selection.</summary>
    [Fact]
    public async Task SearchWorkflow_FiltersByProposalEligibilityAndLoadsSelectedDocument()
    {
        var eligibleByParty = Guid.NewGuid();
        var eligibleByInvoice = Guid.NewGuid();
        var ineligible = Guid.NewGuid();

        var cqrs = new Mock<ICqrsDataProvider>();
        cqrs.Setup(p => p.SendAsync<GridResponse<DocumentMetadata>>(
                "api/Documents",
                HttpMethod.Get,
                null,
                It.Is<IReadOnlyDictionary<string, string?>>(q => q.ContainsKey("globalFilter") && q["approvalStatus"] == DocumentApprovalStatus.Approved.ToString()),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GridResponse<DocumentMetadata>
            {
                Items =
                [
                    new DocumentMetadata { Id = eligibleByParty, Title = "Party Proposal Doc" },
                    new DocumentMetadata { Id = eligibleByInvoice, Title = "Invoice Proposal Doc" },
                    new DocumentMetadata { Id = ineligible, Title = "No Proposal Doc" }
                ],
                Total = 3,
                TotalPages = 1
            });

        cqrs.Setup(p => p.SendAsync<ReadDocumentExtractionDto>($"api/Documents/{eligibleByParty}/extraction?target=Accepted", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadDocumentExtractionDto { DocumentId = eligibleByParty, IsAccepted = true, ApprovalStatus = DocumentApprovalStatus.Approved, Provider = "p", ModelId = "m" });
        cqrs.Setup(p => p.SendAsync<ReadDocumentExtractionDto>($"api/Documents/{eligibleByInvoice}/extraction?target=Accepted", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadDocumentExtractionDto { DocumentId = eligibleByInvoice, IsAccepted = true, ApprovalStatus = DocumentApprovalStatus.Approved, Provider = "p", ModelId = "m" });
        cqrs.Setup(p => p.SendAsync<ReadDocumentExtractionDto>($"api/Documents/{ineligible}/extraction?target=Accepted", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadDocumentExtractionDto { DocumentId = ineligible, IsAccepted = true, ApprovalStatus = DocumentApprovalStatus.Approved, Provider = "p", ModelId = "m" });

        cqrs.Setup(p => p.SendAsync<ReadDocumentPartyMatchesResultDto>($"api/DocumentParties/document/{eligibleByParty}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadDocumentPartyMatchesResultDto { DocumentId = eligibleByParty, RowVersion = "row-v-party", Matches = [new ReadDocumentPartyMatchDto { CandidateId = Guid.NewGuid(), Status = DocumentPartyMatchStatus.Proposed, Role = DocumentPartyRole.Supplier, CustomerId = Guid.NewGuid(), CustomerDisplayName = "A", ExplanationCode = "x" }] });
        cqrs.Setup(p => p.SendAsync<ReadDocumentPartyMatchesResultDto>($"api/DocumentParties/document/{eligibleByInvoice}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadDocumentPartyMatchesResultDto { DocumentId = eligibleByInvoice, RowVersion = "row-v-invoice", Matches = [] });
        cqrs.Setup(p => p.SendAsync<ReadDocumentPartyMatchesResultDto>($"api/DocumentParties/document/{ineligible}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadDocumentPartyMatchesResultDto { DocumentId = ineligible, RowVersion = "row-v-none", Matches = [] });

        cqrs.Setup(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>($"api/DocumentInvoiceCandidates/document/{eligibleByInvoice}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ReadDocumentInvoiceCandidateDto { Id = Guid.NewGuid(), DocumentId = eligibleByInvoice, RowVersion = Guid.NewGuid(), Status = DocumentInvoiceCandidateStatus.Pending }]);
        cqrs.Setup(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>($"api/DocumentInvoiceCandidates/document/{ineligible}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        var page = context.Render<DocumentWorkflowOptionalPage>();

        var setSearch = typeof(DocumentWorkflowOptionalPage).GetMethod("OnWorkflowSearchChanged", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)setSearch.Invoke(page.Instance, ["proposal"])!);

        var search = typeof(DocumentWorkflowOptionalPage).GetMethod("SearchWorkflowAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)search.Invoke(page.Instance, null)!);

        Assert.Contains("Party Proposal Doc", page.Markup);
        Assert.Contains("Invoice Proposal Doc", page.Markup);
        Assert.DoesNotContain("No Proposal Doc", page.Markup);

        var select = typeof(DocumentWorkflowOptionalPage).GetMethod("SelectWorkflowDocumentAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)select.Invoke(page.Instance, [eligibleByParty])!);

        Assert.Equal(eligibleByParty, page.Instance.DocumentId);
        Assert.Contains($"/crm/documents/cases-relationships/{eligibleByParty}", page.Markup);
    }

    /// <summary>Verifies no-match action posts a reject decision with explicit no-match comment.</summary>
    [Fact]
    public async Task Party_NoMatch_PostsRejectDecisionWithComment()
    {
        var documentId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        object? sentBody = null;

        var cqrs = new Mock<ICqrsDataProvider>();
        cqrs.Setup(p => p.SendAsync<object>(
                $"api/DocumentParties/document/{documentId}/decision",
                HttpMethod.Post,
                It.IsAny<object?>(),
                null,
                It.IsAny<CancellationToken>()))
            .Callback<string, HttpMethod, object?, IReadOnlyDictionary<string, string?>?, CancellationToken>((_, _, body, _, _) => sentBody = body)
            .ReturnsAsync((object?)null);

        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        var page = context.Render<DocumentWorkflowOptionalPage>(p => p.Add(c => c.DocumentId, documentId));

        var accepted = new ReadDocumentExtractionDto
        {
            DocumentId = documentId,
            IsAccepted = true,
            ApprovalStatus = DocumentApprovalStatus.Approved,
            Provider = "provider",
            ModelId = "model"
        };
        typeof(DocumentWorkflowOptionalPage).GetField("acceptedExtraction", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(page.Instance, accepted);

        var partyResult = new ReadDocumentPartyMatchesResultDto
        {
            DocumentId = documentId,
            RowVersion = "row-v-no-match",
            Matches = [new ReadDocumentPartyMatchDto { CandidateId = candidateId, Role = DocumentPartyRole.Supplier, Status = DocumentPartyMatchStatus.Proposed, CustomerId = Guid.NewGuid(), CustomerDisplayName = "Supplier GmbH", ExplanationCode = "party.name_match" }]
        };
        typeof(DocumentWorkflowOptionalPage).GetField("partyMatches", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(page.Instance, partyResult);

        var noMatchMethod = typeof(DocumentWorkflowOptionalPage).GetMethod("NoMatchPartyAsync", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(noMatchMethod);

        await page.InvokeAsync(() => (Task)noMatchMethod!.Invoke(page.Instance, [partyResult.Matches[0]])!);

        cqrs.Verify(p => p.SendAsync<object>($"api/DocumentParties/document/{documentId}/decision", HttpMethod.Post, It.IsAny<object?>(), null, It.IsAny<CancellationToken>()), Times.Once);
        Assert.NotNull(sentBody);
        var decision = Assert.IsType<ReviewDocumentPartyMatchDecisionDto>(sentBody);
        Assert.Equal(candidateId, decision.CandidateId);
        Assert.Equal(DocumentPartyMatchDecision.Reject, decision.Decision);
        Assert.Equal(context.Services.GetRequiredService<LanguageService>().T("Documents.OptionalWorkflow.Parties.NoMatch"), decision.Comment);
    }

    /// <summary>Verifies creating a customer from a proposal posts the expected request payload and refreshes party data.</summary>
    [Fact]
    public async Task Party_CreateNewCustomer_PostsRequestAndRefreshes()
    {
        var documentId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        object? sentBody = null;

        var cqrs = new Mock<ICqrsDataProvider>();
        cqrs.Setup(p => p.SendAsync<object>(
                $"api/DocumentParties/document/{documentId}/new-customer",
                HttpMethod.Post,
                It.IsAny<object?>(),
                null,
                It.IsAny<CancellationToken>()))
            .Callback<string, HttpMethod, object?, IReadOnlyDictionary<string, string?>?, CancellationToken>((_, _, body, _, _) => sentBody = body)
            .ReturnsAsync((object?)null);

        cqrs.Setup(p => p.SendAsync<ReadDocumentPartyMatchesResultDto>(
                $"api/DocumentParties/document/{documentId}",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadDocumentPartyMatchesResultDto
            {
                DocumentId = documentId,
                RowVersion = "row-v-refresh",
                Matches = [],
                NewCustomerProposals = []
            });

        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        var page = context.Render<DocumentWorkflowOptionalPage>(p => p.Add(c => c.DocumentId, documentId));

        var accepted = new ReadDocumentExtractionDto
        {
            DocumentId = documentId,
            IsAccepted = true,
            ApprovalStatus = DocumentApprovalStatus.Approved,
            Provider = "provider",
            ModelId = "model"
        };
        typeof(DocumentWorkflowOptionalPage).GetField("acceptedExtraction", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(page.Instance, accepted);

        var proposal = new ReadDocumentPartyNewCustomerProposalDto
        {
            CandidateId = candidateId,
            Role = DocumentPartyRole.Supplier,
            Status = DocumentPartyMatchStatus.Proposed,
            ExplanationCode = "party.new_customer",
            Title = "Ms",
            FamilyName = "Doe",
            GivenName = "Jane",
            CompanyName = "Doe GmbH",
            Iban = "DE44500105175407324931",
            VatId = "DE123"
        };

        var partyResult = new ReadDocumentPartyMatchesResultDto
        {
            DocumentId = documentId,
            RowVersion = "row-v-submit",
            Matches = [],
            NewCustomerProposals = [proposal]
        };
        typeof(DocumentWorkflowOptionalPage).GetField("partyMatches", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(page.Instance, partyResult);

        var submit = typeof(DocumentWorkflowOptionalPage).GetMethod("SubmitNewCustomerProposalAsync", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(submit);

        await page.InvokeAsync(() => (Task)submit!.Invoke(page.Instance, [proposal])!);

        cqrs.Verify(p => p.SendAsync<object>($"api/DocumentParties/document/{documentId}/new-customer", HttpMethod.Post, It.IsAny<object?>(), null, It.IsAny<CancellationToken>()), Times.Once);
        cqrs.Verify(p => p.SendAsync<ReadDocumentPartyMatchesResultDto>($"api/DocumentParties/document/{documentId}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()), Times.Once);
        Assert.NotNull(sentBody);
        var request = Assert.IsType<CreateDocumentPartyCustomerDto>(sentBody);
        Assert.Equal(candidateId, request.CandidateId);
        Assert.Equal("row-v-submit", request.RowVersion);
        Assert.Equal("Doe", request.FamilyName);
        Assert.Equal("Jane", request.GivenName);
        Assert.Equal("Doe GmbH", request.CompanyName);
    }

    /// <summary>Verifies a 409 create-customer conflict shows concurrency feedback and reloads proposals.</summary>
    [Fact]
    public async Task Party_CreateNewCustomer_OnConflict_ShowsConcurrencyAndReloads()
    {
        var documentId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var endpoint = $"api/DocumentParties/document/{documentId}/new-customer";

        var cqrs = new Mock<ICqrsDataProvider>();
        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        var notifier = context.Services.GetRequiredService<IApiExceptionNotifier>();
        var error = new ApiErrorResponse(null!, null!, 409, null!, "documents.extraction_concurrency_conflict", [], null!);

        cqrs.Setup(p => p.SendAsync<object>(endpoint, HttpMethod.Post, It.IsAny<object?>(), null, It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                await notifier.NotifyAsync(new ApiExceptionNotification(endpoint, HttpMethod.Post, error, null!), CancellationToken.None);
                return null!;
            });

        cqrs.Setup(p => p.SendAsync<ReadDocumentPartyMatchesResultDto>($"api/DocumentParties/document/{documentId}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadDocumentPartyMatchesResultDto { DocumentId = documentId, RowVersion = "row-v-after-409", Matches = [], NewCustomerProposals = [] });

        var page = context.Render<DocumentWorkflowOptionalPage>(p => p.Add(c => c.DocumentId, documentId));
        var accepted = new ReadDocumentExtractionDto { DocumentId = documentId, IsAccepted = true, ApprovalStatus = DocumentApprovalStatus.Approved, Provider = "p", ModelId = "m" };
        typeof(DocumentWorkflowOptionalPage).GetField("acceptedExtraction", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(page.Instance, accepted);
        var proposal = new ReadDocumentPartyNewCustomerProposalDto { CandidateId = candidateId, Role = DocumentPartyRole.Supplier, Status = DocumentPartyMatchStatus.Proposed, Title = "T", FamilyName = "F", GivenName = "G" };
        typeof(DocumentWorkflowOptionalPage).GetField("partyMatches", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(page.Instance,
            new ReadDocumentPartyMatchesResultDto { DocumentId = documentId, RowVersion = "row-v-conflict", Matches = [], NewCustomerProposals = [proposal] });

        var submit = typeof(DocumentWorkflowOptionalPage).GetMethod("SubmitNewCustomerProposalAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)submit.Invoke(page.Instance, [proposal])!);

        cqrs.Verify(p => p.SendAsync<ReadDocumentPartyMatchesResultDto>($"api/DocumentParties/document/{documentId}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()), Times.Once);
        var languaggeService = context.Services.GetRequiredService<LanguageService>();
        var expectedMessage = languaggeService.T("documents.extraction_concurrency_conflict");
        page.WaitForAssertion(() => Assert.Contains(expectedMessage, page.Markup));
    }

    /// <summary>Verifies a 404 create-customer response shows proposal-unavailable feedback and reloads proposals.</summary>
    [Fact]
    public async Task Party_CreateNewCustomer_OnNotFound_ShowsUnavailableAndReloads()
    {
        var documentId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var endpoint = $"api/DocumentParties/document/{documentId}/new-customer";

        var cqrs = new Mock<ICqrsDataProvider>();
        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        var notifier = context.Services.GetRequiredService<IApiExceptionNotifier>();
        var error = new ApiErrorResponse(null!, null!, 404, null!, "Documents.OptionalWorkflow.Parties.NewCustomer.ProposalNotAvailable", [], null!);

        cqrs.Setup(p => p.SendAsync<object>(endpoint, HttpMethod.Post, It.IsAny<object?>(), null, It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                await notifier.NotifyAsync(new ApiExceptionNotification(endpoint, HttpMethod.Post, error, null!), CancellationToken.None);
                return null!;
            });

        cqrs.Setup(p => p.SendAsync<ReadDocumentPartyMatchesResultDto>($"api/DocumentParties/document/{documentId}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadDocumentPartyMatchesResultDto { DocumentId = documentId, RowVersion = "row-v-after-404", Matches = [], NewCustomerProposals = [] });

        var page = context.Render<DocumentWorkflowOptionalPage>(p => p.Add(c => c.DocumentId, documentId));
        var accepted = new ReadDocumentExtractionDto { DocumentId = documentId, IsAccepted = true, ApprovalStatus = DocumentApprovalStatus.Approved, Provider = "p", ModelId = "m" };
        typeof(DocumentWorkflowOptionalPage).GetField("acceptedExtraction", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(page.Instance, accepted);
        var proposal = new ReadDocumentPartyNewCustomerProposalDto { CandidateId = candidateId, Role = DocumentPartyRole.Supplier, Status = DocumentPartyMatchStatus.Proposed, Title = "T", FamilyName = "F", GivenName = "G" };
        typeof(DocumentWorkflowOptionalPage).GetField("partyMatches", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(page.Instance,
            new ReadDocumentPartyMatchesResultDto { DocumentId = documentId, RowVersion = "row-v-not-found", Matches = [], NewCustomerProposals = [proposal] });

        var submit = typeof(DocumentWorkflowOptionalPage).GetMethod("SubmitNewCustomerProposalAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)submit.Invoke(page.Instance, [proposal])!);

        cqrs.Verify(p => p.SendAsync<ReadDocumentPartyMatchesResultDto>($"api/DocumentParties/document/{documentId}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()), Times.Once);
        page.WaitForAssertion(() => Assert.Contains(context.Services.GetRequiredService<LanguageService>().T("Documents.OptionalWorkflow.Parties.NewCustomer.ProposalNotAvailable"), page.Markup));
    }

    private static string Translate(BunitContext context, string key) =>
        context.Services.GetRequiredService<LanguageService>().T(key);
}
