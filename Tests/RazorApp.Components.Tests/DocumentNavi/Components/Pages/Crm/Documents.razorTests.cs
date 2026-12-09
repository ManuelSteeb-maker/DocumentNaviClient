using Bunit;
using Bunit.TestDoubles;
using DocumentNavi.ServiceExtensions;
using DocumentNavi.Services.Documents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using Moq;
using MudBlazor;
using Razor.Components.GenericEdit;
using Razor.Components.GenericGrid;
using Razor.Components.Indicators;
using Razor.Components.JobUpdates;
using Razor.Components.Shared;
using Razor.Components.TreeList;
using Razor.Cqrs;
using Razor.Grid;
using Razor.Services;
using Razor.SignalR;
using Razor.Uploads;
using System.Net;
using System.Reflection;
using System.Text;
using DocumentNavi.Models.Crm;
using DocumentGrid = Razor.Components.GenericGrid.GenericGrid<DocumentNavi.Models.Crm.DocumentMetadata>;
using DocumentsPage = global::DocumentNavi.Components.Pages.Crm.DocumentAi.Documents;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;

/// <summary>Tests document page rendering with the framework upload control in the CRUD toolbar.</summary>
public sealed class DocumentsRazorTests
{
    /// <summary>Verifies admins get the toolbar upload control and the persisted document grid configuration.</summary>
    [Fact]
    public async Task Render_AdminPage_ShowsToolbarUploadAndCrudConfiguration()
    {
        await using var context = await CreateContext(role: "admin");

        var page = context.Render<DocumentsPage>();

        Assert.Equal("admin", typeof(DocumentsPage).GetCustomAttribute<AuthorizeAttribute>()!.Roles);
        Assert.Equal("/crm/documents", typeof(DocumentsPage).GetCustomAttribute<RouteAttribute>()!.Template);
        Assert.DoesNotContain(Translate(context, "Documents.Limits"), page.Markup);

        var grid = page.FindComponent<DocumentGrid>().Instance;
        Assert.NotNull(grid.ToolbarContent);
        Assert.True(grid.EnableDeleteAction);
        Assert.True(grid.EnableEditAction);
        Assert.Equal("api/Documents", grid.ApiEndpoint);
        Assert.Equal(GridRowDetailLoadMode.OnDemand, grid.RowDetailLoadMode);
        Assert.NotNull(grid.RowDetailTemplate);
        var templates = grid.CellTemplates!;
        Assert.Contains(nameof(DocumentMetadata.ProcessingStatus), templates.Keys);
        Assert.Contains(nameof(DocumentMetadata.ClassificationConfidence), templates.Keys);
        Assert.Contains(nameof(DocumentMetadata.ApprovalStatus), templates.Keys);
    }

    /// <summary>Verifies review toolbar navigation includes encoded return-url context from the current documents route.</summary>
    [Fact]
    public async Task ToolbarReviewLink_PreservesDocumentsContextInReturnUrl()
    {
        await using var context = await CreateContext(role: "admin");
        context.Services.GetRequiredService<NavigationManager>().NavigateTo("/crm/documents?categoryKey=abc");

        var page = context.Render<DocumentsPage>();
        var reviewButton = page.FindComponents<MudButton>()
            .Single(b => (b.Instance.Href ?? string.Empty).StartsWith("/crm/documents/review", StringComparison.Ordinal));

        Assert.Equal("/crm/documents/review?facet=pending&returnUrl=%2Fcrm%2Fdocuments%3FcategoryKey%3Dabc", reviewButton.Instance.Href);
    }

    /// <summary>Verifies users without admin role see authorization feedback and no document controls.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("viewer")]
    public async Task Authorization_WithoutAdmin_HidesUploadAndCrud(string? role)
    {
        await using var context = await CreateContext(role: role);

        var page = context.Render<DocumentsPage>();

        Assert.Empty(page.FindComponents<MudButton>());
        Assert.Empty(page.FindComponents<DocumentGrid>());
        Assert.Contains(Translate(context, "Documents.Error.Authorization"), page.FindComponent<MudAlert>().Markup);
    }

    /// <summary>Verifies the extraction tab renders a single tree that loads categories with pending-only filtering.</summary>
    [Fact]
    public async Task ExtractionTree_LoadsCategoriesWithPendingOnlyQuery()
    {
        var cqrs = new Mock<ICqrsDataProvider>();
        cqrs.Setup(p => p.SendAsync<GridResponse<ReadDocumentCategoryGroupDto>>("api/Documents/extraction/groups", HttpMethod.Get,
                null, It.Is<IReadOnlyDictionary<string, string?>>(q => q["pendingOnly"] == "true"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GridResponse<ReadDocumentCategoryGroupDto> { Items = [], Total = 0 });
        await using var context = await CreateContext("admin", services => services.AddSingleton(cqrs.Object));

        var page = context.Render<DocumentsPage>();
        var extractionsTab = page.FindAll(".mud-tab").Single(t => t.TextContent.Contains(Translate(context, "Documents.Tab.Extractions")));
        extractionsTab.Click();

        page.WaitForAssertion(() => cqrs.Verify(p => p.SendAsync<GridResponse<ReadDocumentCategoryGroupDto>>(
            "api/Documents/extraction/groups", HttpMethod.Get, null,
            It.Is<IReadOnlyDictionary<string, string?>>(q => q["pendingOnly"] == "true"), It.IsAny<CancellationToken>()), Times.AtLeastOnce));
        var tree = page.FindComponent<TreeList<ExtractionTreeNode>>();
        Assert.NotNull(tree.Instance.LoadChildrenAsync);
        Assert.Null(tree.Instance.ChildrenSelector);
        Assert.Equal(20, tree.Instance.MaxSelection);
        Assert.Equal(TreeListSelectionMode.Multiple, tree.Instance.SelectionMode);
    }

    /// <summary>Verifies category and document selections are sent as mutually exclusive bulk-review selectors.</summary>
    [Fact]
    public async Task BulkReview_SendsCategoryIdsOnlyForCategorySelection()
    {
        var categoryId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        object? sentBody = null;
        var cqrs = new Mock<ICqrsDataProvider>();
        cqrs.Setup(p => p.SendAsync<object>("api/Documents/extraction/bulk-review", HttpMethod.Post, It.IsAny<object?>(), null, It.IsAny<CancellationToken>()))
            .Callback<string, HttpMethod, object?, IReadOnlyDictionary<string, string?>?, CancellationToken>((_, _, body, _, _) => sentBody = body)
            .ReturnsAsync((object?)null);
        await using var context = await CreateContext("admin", services => services.AddSingleton(cqrs.Object));

        var page = context.Render<DocumentsPage>();
        var instance = page.Instance;
        typeof(DocumentsPage).GetField("selectedExtractionNodes", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(instance, new[] { ExtractionTreeNode.ForCategory(new ReadDocumentCategoryGroupDto { CategoryId = categoryId }) });
        typeof(DocumentsPage).GetField("bulkReviewJobId", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(instance, jobId);
        var review = typeof(DocumentsPage).GetMethod("BulkReviewAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)review.Invoke(instance, [DocumentApprovalStatus.Approved])!);

        var body = System.Text.Json.JsonSerializer.SerializeToElement(sentBody);
        Assert.True(body.TryGetProperty("CategoryIds", out _));
        Assert.False(body.TryGetProperty("DocumentIds", out _));
    }

    /// <summary>Verifies selected category reevaluation queues the single-category endpoint with manual trigger.</summary>
    [Fact]
    public async Task ReevaluateSelectedCategories_QueuesSingleCategoryReevaluation()
    {
        var categoryId = Guid.NewGuid();
        var acceptedJob = new ReevaluateDocumentExtractionsJobDto { JobId = Guid.NewGuid() };
        var reevaluationClient = new Mock<IDocumentReevaluationClient>();
        reevaluationClient.Setup(c => c.ReevaluateExtractionsAsync(
                It.Is<ReevaluateDocumentExtractionsDto>(r => r.CategoryId == categoryId && r.Trigger == DocumentReevaluationTrigger.Manual),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(acceptedJob);
        await using var context = await CreateContext("admin", services => services.AddSingleton(reevaluationClient.Object));

        var page = context.Render<DocumentsPage>();
        var instance = page.Instance;
        typeof(DocumentsPage).GetField("selectedExtractionNodes", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(instance, new[] { ExtractionTreeNode.ForCategory(new ReadDocumentCategoryGroupDto { CategoryId = categoryId }) });

        var method = typeof(DocumentsPage).GetMethod("ReevaluateSelectedCategoriesAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)method.Invoke(instance, null)!);

        reevaluationClient.Verify(c => c.ReevaluateExtractionsAsync(It.IsAny<ReevaluateDocumentExtractionsDto>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(acceptedJob.JobId, typeof(DocumentsPage).GetField("reevaluationJobId", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(instance));
    }

    /// <summary>Verifies approving AI-suggested categories posts only those category IDs to the bulk-approve endpoint.</summary>
    [Fact]
    public async Task AiCategoryApproval_SendsOnlyAiSuggestedCategoryIds()
    {
        var aiCategoryId = Guid.NewGuid();
        var manualCategoryId = Guid.NewGuid();
        object? sentBody = null;
        var cqrs = new Mock<ICqrsDataProvider>();
        cqrs.Setup(p => p.SendAsync<object>("api/DocumentCategory/bulk-approve", HttpMethod.Post, It.IsAny<object?>(), null, It.IsAny<CancellationToken>()))
            .Callback<string, HttpMethod, object?, IReadOnlyDictionary<string, string?>?, CancellationToken>((_, _, body, _, _) => sentBody = body)
            .ReturnsAsync((object?)null);
        await using var context = await CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        context.ComponentFactories.AddStub<JobUpdatePanel>();

        var page = context.Render<DocumentsPage>();
        var instance = page.Instance;
        typeof(DocumentsPage).GetField("selectedExtractionNodes", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(instance, new[]
            {
                ExtractionTreeNode.ForCategory(new ReadDocumentCategoryGroupDto { CategoryId = aiCategoryId, IsAiSuggested = true }),
                ExtractionTreeNode.ForCategory(new ReadDocumentCategoryGroupDto { CategoryId = manualCategoryId, IsAiSuggested = false }),
            });
        var review = typeof(DocumentsPage).GetMethod("ReviewSelectedAiCategoriesAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)review.Invoke(instance, [DocumentApprovalStatus.Approved])!);

        var ids = System.Text.Json.JsonSerializer.Deserialize<List<Guid>>(System.Text.Json.JsonSerializer.SerializeToElement(sentBody).GetProperty("Ids").GetRawText());
        Assert.Equal([aiCategoryId], ids);
    }

    /// <summary>Verifies rejecting AI-suggested categories sends one rejected status update per selected AI category.</summary>
    [Fact]
    public async Task AiCategoryRejection_UpdatesEachAiCategoryAsRejected()
    {
        var aiCategoryId = Guid.NewGuid();
        var manualCategoryId = Guid.NewGuid();
        var cqrs = new Mock<ICqrsDataProvider>();
        cqrs.Setup(p => p.SendAsync<object>(It.IsAny<string>(), HttpMethod.Put, It.IsAny<object?>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((object?)null);
        await using var context = await CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        context.ComponentFactories.AddStub<JobUpdatePanel>();

        var page = context.Render<DocumentsPage>();
        var instance = page.Instance;
        typeof(DocumentsPage).GetField("selectedExtractionNodes", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(instance, new[]
            {
                ExtractionTreeNode.ForCategory(new ReadDocumentCategoryGroupDto { CategoryId = aiCategoryId, IsAiSuggested = true }),
                ExtractionTreeNode.ForCategory(new ReadDocumentCategoryGroupDto { CategoryId = manualCategoryId, IsAiSuggested = false }),
            });
        var review = typeof(DocumentsPage).GetMethod("ReviewSelectedAiCategoriesAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)review.Invoke(instance, [DocumentApprovalStatus.Rejected])!);

        cqrs.Verify(p => p.SendAsync<object>($"api/DocumentCategory/{aiCategoryId}", HttpMethod.Put,
            It.Is<object?>(b => b is UpdateDocumentCategoryDto && ((UpdateDocumentCategoryDto)b).ApprovalStatus == DocumentApprovalStatus.Rejected),
            null, It.IsAny<CancellationToken>()), Times.Once);
        cqrs.Verify(p => p.SendAsync<object>(It.Is<string>(u => u.Contains(manualCategoryId.ToString())), It.IsAny<HttpMethod>(), It.IsAny<object?>(), null, It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>Verifies the Unclassified group is always placed after all named categories.</summary>
    [Fact]
    public async Task ExtractionTree_PlacesUnclassifiedGroupLast()
    {
        var cqrs = new Mock<ICqrsDataProvider>();
        cqrs.Setup(p => p.SendAsync<GridResponse<ReadDocumentCategoryGroupDto>>("api/Documents/extraction/groups", HttpMethod.Get,
                null, It.IsAny<IReadOnlyDictionary<string, string?>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GridResponse<ReadDocumentCategoryGroupDto>
            {
                Items = [new ReadDocumentCategoryGroupDto { CategoryId = null, CategoryName = string.Empty }, new ReadDocumentCategoryGroupDto { CategoryId = Guid.NewGuid(), CategoryName = "Invoices" }],
                Total = 2,
            });
        await using var context = await CreateContext("admin", services => services.AddSingleton(cqrs.Object));

        var page = context.Render<DocumentsPage>();
        page.FindAll(".mud-tab").Single(t => t.TextContent.Contains(Translate(context, "Documents.Tab.Extractions"))).Click();

        page.WaitForState(() => page.FindComponents<TreeList<ExtractionTreeNode>>().Count > 0);
        var tree = page.FindComponent<TreeList<ExtractionTreeNode>>();
        page.WaitForAssertion(() => Assert.Equal(2, tree.Instance.Items!.Count()));
        Assert.Null(tree.Instance.Items!.Last().Category!.CategoryId);
    }

    /// <summary>Verifies the category tree reloads after a bulk review job completes.</summary>
    [Fact]
    public async Task BulkReviewCompletion_ReloadsExtractionGroups()
    {
        var cqrs = new Mock<ICqrsDataProvider>();
        cqrs.Setup(p => p.SendAsync<GridResponse<ReadDocumentCategoryGroupDto>>("api/Documents/extraction/groups", HttpMethod.Get,
                null, It.IsAny<IReadOnlyDictionary<string, string?>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GridResponse<ReadDocumentCategoryGroupDto> { Items = [], Total = 0 });
        await using var context = await CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        var page = context.Render<DocumentsPage>();
        var instance = page.Instance;
        var completed = typeof(DocumentsPage).GetMethod("HandleBulkReviewCompletedAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

        await page.InvokeAsync(() => (Task)completed.Invoke(instance, [new JobUpdateState(context.Services.GetRequiredService<LanguageService>())])!);

        cqrs.Verify(p => p.SendAsync<GridResponse<ReadDocumentCategoryGroupDto>>("api/Documents/extraction/groups", HttpMethod.Get,
            null, It.IsAny<IReadOnlyDictionary<string, string?>>(), It.IsAny<CancellationToken>()), Times.AtLeast(2));
    }

    /// <summary>Verifies the grid exposes processing status as a column so failed scans are visible in the list.</summary>
    [Fact]
    public void DocumentGrid_ExposesProcessingStatusColumn()
    {
        var property = typeof(DocumentMetadata).GetProperty(nameof(DocumentMetadata.ProcessingStatus));
        var column = property!.GetCustomAttribute<Razor.Components.GenericGrid.GridColumnAttribute>();

        Assert.NotNull(column);
        Assert.Equal("Documents.ProcessingStatus", column!.DisplayName);
    }

    /// <summary>Verifies extraction job panels listen to the documented hub and completion event.</summary>
    [Fact]
    public async Task ExtractionJobPanels_UseDocumentedHubAndEvents()
    {
        await using var context = await CreateContext(role: "admin");

        var page = context.Render<DocumentsPage>();

        var extractionPanels = page.FindComponents<JobUpdatePanel>()
            .Where(p => p.Instance.HubName == "DocumentExtractionNotifications")
            .ToArray();
        Assert.True(extractionPanels.Length >= 2);
        Assert.All(extractionPanels, panel =>
        {
            Assert.Equal("ReceiveProgress", panel.Instance.ProgressEventName);
            Assert.Equal("JobCompleted", panel.Instance.CompletedEventName);
            Assert.Equal(JobUpdateDisplayMode.Snackbar, panel.Instance.DisplayMode);
        });
    }

    /// <summary>Live notifications update listed metadata without reloading the grid or eagerly loading collapsed details.</summary>
    [Fact]
    public async Task ScanNotification_UpdatesMetadataWithoutReplacingOrReloadingGrid()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid(), Title = "document", ProcessingStatus = DocumentProcessingStatus.Processing };
        var data = new Mock<Razor.Grid.IGridDataProvider>();
        data.Setup(p => p.FetchAsync<DocumentMetadata>(It.IsAny<string>(), It.IsAny<Razor.Grid.GridQuery>()))
            .ReturnsAsync(new Razor.Grid.GridResponse<DocumentMetadata> { Items = [document], Total = 1 });
        var cqrs = new Mock<ICqrsDataProvider>();
        cqrs.Setup(p => p.SendAsync<DocumentMetadata>($"api/Documents/{document.Id}", HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync(new DocumentMetadata
            { Id = document.Id, ProcessingStatus = DocumentProcessingStatus.Failed, LastFailedStep = DocumentProcessingStep.Analysis });
        cqrs.Setup(p => p.SendAsync<ReadDocumentBatchStatusDto>(It.IsAny<string>(), HttpMethod.Get,
                null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadDocumentBatchStatusDto
            {
                JobId = Guid.NewGuid(),
                Total = 1,
                Failed = 1,
                Items = [new ReadDocumentBatchItemStatusDto { DocumentId = document.Id, State = "Failed", Attempt = 2, RetryCount = 1, ErrorCode = "documents.batch.analysis_failed", LastUpdatedAt = DateTime.UtcNow }]
            });
        await using var context = await CreateContext("admin", services =>
        {
            services.AddSingleton(data.Object);
            services.AddSingleton(cqrs.Object);
        });
        context.ComponentFactories.AddStub<JobUpdatePanel>();
        var page = context.Render<DocumentsPage>();
        page.WaitForAssertion(() => Assert.Contains("document", page.Markup));
        var grid = page.FindComponent<DocumentGrid>().Instance;
        var fetches = data.Invocations.Count;
        var panel = page.FindComponents<Stub<JobUpdatePanel>>().Single(p => p.Instance.Parameters.Get(c => c.HubName) == "DocumentScanNotifications");
        var state = new JobUpdateState(context.Services.GetRequiredService<LanguageService>())
        { JobKey = panel.Instance.Parameters.Get(c => c.JobKey)?.ToString() };
        state.SetProgress(50, "RAW PROGRESS");
        await page.InvokeAsync(() => panel.Instance.Parameters.Get(c => c.StateChanged).InvokeAsync(state));
        Assert.Same(grid, page.FindComponent<DocumentGrid>().Instance);
        Assert.Equal(fetches, data.Invocations.Count);
        Assert.Equal(DocumentProcessingStatus.Failed, document.ProcessingStatus);
        Assert.Equal(DocumentProcessingStep.Analysis, document.LastFailedStep);
        Assert.DoesNotContain("RAW PROGRESS", page.Markup);
        Assert.Contains("documents.batch.analysis_failed", page.Markup);
        cqrs.Verify(p => p.SendAsync<ReadDocumentBatchStatusDto>(It.Is<string>(e => e.Contains("api/DocumentBatch/")), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        cqrs.Verify(p => p.SendAsync<List<ReadDocumentProcessingStepDto>>(It.IsAny<string>(), It.IsAny<HttpMethod>(),
            It.IsAny<object>(), It.IsAny<IReadOnlyDictionary<string, string?>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>The real document grid renders processing, review, confidence and failed-stage cell templates.</summary>
    [Fact]
    public async Task RealGrid_RendersIndicatorCellTemplates()
    {
        var document = new DocumentMetadata
        {
            Id = Guid.NewGuid(),
            Title = "indicator-document",
            CategoryName = "Invoices",
            ProcessingStatus = DocumentProcessingStatus.Failed,
            LastFailedStep = DocumentProcessingStep.Analysis,
            ClassificationConfidence = 0.65m,
            ApprovalStatus = DocumentApprovalStatus.Rejected
        };
        var data = new Mock<Razor.Grid.IGridDataProvider>();
        data.Setup(p => p.FetchAsync<DocumentMetadata>(It.IsAny<string>(), It.IsAny<Razor.Grid.GridQuery>()))
            .ReturnsAsync(new Razor.Grid.GridResponse<DocumentMetadata> { Items = [document], Total = 1 });
        await using var context = await CreateContext("admin", services => services.AddSingleton(data.Object));
        context.ComponentFactories.AddStub<JobUpdatePanel>();
        var page = context.Render<DocumentsPage>();
        page.WaitForAssertion(() => Assert.Contains("indicator-document", page.Markup));
        var processing = page.FindComponents<StatusChip>().Single(c =>
            c.Instance.Text.Contains(Translate(context, "Documents.Processing.Failed")));
        Assert.Equal(StatusSeverity.Error, processing.Instance.Severity);
        Assert.Contains(Translate(context, "Documents.Pipeline.Analysis"), processing.Instance.Text);
        Assert.Contains(page.FindComponents<StatusChip>(), c =>
            c.Instance.Text == Translate(context, "Documents.Review.Rejected") && c.Instance.Severity == StatusSeverity.Error);
        var confidence = Assert.Single(page.FindComponents<ConfidenceIndicator>());
        Assert.Equal(0.65m, confidence.Instance.Value);
        Assert.Equal(ConfidenceIndicatorVariant.Bar, confidence.Instance.Variant);
        Assert.Contains("Invoices", page.Markup);
        Assert.Equal("Documents.LastFailedStep", typeof(DocumentMetadata).GetProperty(nameof(DocumentMetadata.LastFailedStep))!
            .GetCustomAttribute<GridColumnAttribute>()!.DisplayName);
        Assert.True(typeof(DocumentMetadata).GetProperty(nameof(DocumentMetadata.LastFailedStep))!
            .GetCustomAttribute<GridColumnAttribute>()!.Visible);
        Assert.Equal(typeof(DocumentProcessingStep), Nullable.GetUnderlyingType(
            typeof(DocumentMetadata).GetProperty(nameof(DocumentMetadata.LastFailedStep))!.PropertyType));
        Assert.Null(page.FindComponent<DocumentGrid>().Instance.IsColumnFilterDisabled);
    }

    /// <summary>The real grid opens the existing editor with authenticated preview, metadata actions and extraction sections.</summary>
    [Fact]
    public async Task GridEditAction_PreservesEditorPreviewAndActions()
    {
        var data = new Mock<Razor.Grid.IGridDataProvider>();
        data.Setup(p => p.FetchAsync<DocumentMetadata>(It.IsAny<string>(), It.IsAny<Razor.Grid.GridQuery>()))
            .ReturnsAsync(new Razor.Grid.GridResponse<DocumentMetadata>());
        await using var context = await CreateContext("admin", services => services.AddSingleton(data.Object));
        context.ComponentFactories.AddStub<JobUpdatePanel>();
        context.ComponentFactories.AddStub<GenericEdit<DocumentEditModel>>();
        var page = context.Render<DocumentsPage>();
        var grid = page.FindComponent<DocumentGrid>().Instance;
        Assert.True(grid.EnableEditAction);
        Assert.True(grid.EnableDeleteAction);
        Assert.True(grid.UseFullDeleteAction);
        Assert.True(grid.OnDeleteAction.HasDelegate);
        var id = Guid.NewGuid();
        await page.InvokeAsync(() => grid.OnEditAction.InvokeAsync(id));
        var editor = page.FindComponent<Stub<GenericEdit<DocumentEditModel>>>().Instance.Parameters;
        Assert.Equal(id, editor.Get(c => c.EditId));
        Assert.Equal("api/Documents", editor.Get(c => c.GetEndpoint));
        Assert.Equal("api/Documents", editor.Get(c => c.SaveEndpoint));
        Assert.Equal("api/Documents/{id:guid}/content", editor.Get(c => c.ImageDownloadEndpoint));
        Assert.Single(editor.Get(c => c.CollectionSections)!);
        var preview = typeof(DocumentEditModel).GetProperty(nameof(DocumentEditModel.Data))!.GetCustomAttribute<GridEditAttribute>()!;
        Assert.True(preview.IsImage);
        Assert.False(preview.AllowUpload);
        Assert.False(preview.AllowDelete);
        await page.InvokeAsync(() => editor.Get(c => c.OnCancelled).InvokeAsync());
        Assert.Empty(page.FindComponents<Stub<GenericEdit<DocumentEditModel>>>());
    }

    /// <summary>Upload scan progress remains visible inline while active and is safely hidden after completion.</summary>
    [Fact]
    public async Task UploadScanProgress_RemainsVisibleInlineAndSanitizesMessages()
    {
        await using var context = await CreateContext("admin");
        context.ComponentFactories.AddStub<JobUpdatePanel>();
        var page = context.Render<DocumentsPage>();
        var id = Guid.NewGuid();
        var uploader = page.FindComponent<DocumentUpload<DocumentMetadata>>();
        await page.InvokeAsync(() => uploader.Instance.OnBulkUploaded.InvokeAsync(
            new DocumentBulkUploadResponse<DocumentMetadata>([], id)));
        var panel = page.FindComponents<Stub<JobUpdatePanel>>().Single(p =>
            p.Instance.Parameters.Get(c => c.HubName) == "DocumentScanNotifications");
        Assert.True(panel.Instance.Parameters.Get(c => c.IsVisible));
        Assert.Equal(JobUpdateDisplayMode.Inline, panel.Instance.Parameters.Get(c => c.DisplayMode));
        var state = new JobUpdateState(context.Services.GetRequiredService<LanguageService>()) { JobKey = id.ToString() };
        state.SetProgress(50, "RAW SERVICE TEXT");
        await page.InvokeAsync(() => panel.Instance.Parameters.Get(c => c.StateChanged).InvokeAsync(state));
        Assert.Equal(50, state.ProgressPercent);
        Assert.DoesNotContain("RAW SERVICE TEXT", state.Message ?? "");
        state.SetCompleted("RAW COMPLETION");
        await page.InvokeAsync(() => panel.Instance.Parameters.Get(c => c.StateChanged).InvokeAsync(state));
        Assert.False(panel.Instance.Parameters.Get(c => c.IsVisible));
        Assert.DoesNotContain("RAW COMPLETION", state.CompletionMessage ?? "");
    }

    /// <summary>A delayed prior job terminal refresh cannot mutate rows or hide progress belonging to a new scan job.</summary>
    [Fact]
    public async Task OldTerminalRefresh_DoesNotHideOrResetNewJob()
    {
        var document = new DocumentMetadata
        {
            Id = Guid.NewGuid(),
            Title = "delayed-document",
            ProcessingStatus = DocumentProcessingStatus.Processing
        };
        var data = new Mock<Razor.Grid.IGridDataProvider>();
        data.Setup(p => p.FetchAsync<DocumentMetadata>(It.IsAny<string>(), It.IsAny<Razor.Grid.GridQuery>()))
            .ReturnsAsync(new Razor.Grid.GridResponse<DocumentMetadata> { Items = [document], Total = 1 });
        var metadata = new TaskCompletionSource<DocumentMetadata?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cqrs = new Mock<ICqrsDataProvider>();
        CancellationToken oldToken = default;
        cqrs.Setup(p => p.SendAsync<DocumentMetadata>($"api/Documents/{document.Id}", HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>()))
            .Callback<string, HttpMethod, object?, IReadOnlyDictionary<string, string?>?, CancellationToken>(
                (_, _, _, _, token) => oldToken = token).Returns(metadata.Task);
        await using var context = await CreateContext("admin", services =>
        {
            services.AddSingleton(data.Object);
            services.AddSingleton(cqrs.Object);
        });
        context.ComponentFactories.AddStub<JobUpdatePanel>();
        var page = context.Render<DocumentsPage>();
        page.WaitForAssertion(() => Assert.Contains("delayed-document", page.Markup));
        var uploader = page.FindComponent<DocumentUpload<DocumentMetadata>>();
        var previousId = Guid.NewGuid();
        await page.InvokeAsync(() => uploader.Instance.OnBulkUploaded.InvokeAsync(
            new DocumentBulkUploadResponse<DocumentMetadata>([], previousId)));
        var panel = page.FindComponents<Stub<JobUpdatePanel>>().Single(p =>
            p.Instance.Parameters.Get(c => c.HubName) == "DocumentScanNotifications");
        var state = new JobUpdateState(context.Services.GetRequiredService<LanguageService>()) { JobKey = previousId.ToString() };
        state.SetCompleted("completed");
        var oldRefresh = page.InvokeAsync(() => panel.Instance.Parameters.Get(c => c.StateChanged).InvokeAsync(state));
        page.WaitForAssertion(() => cqrs.Verify(p => p.SendAsync<DocumentMetadata>($"api/Documents/{document.Id}",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>()), Times.Once));
        var newId = Guid.NewGuid();
        await page.InvokeAsync(() => uploader.Instance.OnBulkUploaded.InvokeAsync(
            new DocumentBulkUploadResponse<DocumentMetadata>([], newId)));
        Assert.True(oldToken.IsCancellationRequested);
        metadata.SetResult(new DocumentMetadata { Id = document.Id, ProcessingStatus = DocumentProcessingStatus.Completed });
        await oldRefresh;
        Assert.Equal(newId, panel.Instance.Parameters.Get(c => c.JobKey));
        Assert.True(panel.Instance.Parameters.Get(c => c.IsVisible));
        Assert.Equal(DocumentProcessingStatus.Processing, document.ProcessingStatus);
    }

    /// <summary>Verifies operational document endpoint query includes combined server-side filters and assignee scope.</summary>
    [Fact]
    public async Task BuildDocumentGridEndpoint_IncludesOperationalFiltersAndAssignee()
    {
        await using var context = await CreateContext(role: "admin");
        var page = context.Render<DocumentsPage>();
        var instance = page.Instance;

        typeof(DocumentsPage).GetField("operationalSearchText", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(instance, "iban de");
        typeof(DocumentsPage).GetField("operationalFrom", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(instance, new DateTime(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc));
        typeof(DocumentsPage).GetField("operationalTo", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(instance, new DateTime(2026, 1, 31, 22, 30, 0, DateTimeKind.Utc));
        typeof(DocumentsPage).GetField("operationalApprovalStatus", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(instance, DocumentApprovalStatus.Pending);
        typeof(DocumentsPage).GetField("operationalAssigneeUserId", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(instance, Guid.NewGuid().ToString("D"));

        var endpoint = (string)typeof(DocumentsPage).GetMethod("BuildDocumentGridEndpoint", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(instance, null)!;

        Assert.StartsWith("api/Documents?", endpoint, StringComparison.Ordinal);
        Assert.Contains("globalFilter=iban%20de", endpoint, StringComparison.Ordinal);
        Assert.Contains("approvalStatus=Pending", endpoint, StringComparison.Ordinal);
        Assert.Contains("assigneeUserId=", endpoint, StringComparison.Ordinal);
        Assert.Contains("from=", endpoint, StringComparison.Ordinal);
        Assert.Contains("to=", endpoint, StringComparison.Ordinal);
    }

    /// <summary>Verifies operational saved views persist per-user settings through the existing user-setting endpoints.</summary>
    [Fact]
    public async Task SaveOperationalView_PersistsUserSettingPayload()
    {
        DocumentReviewUserSetting? savedBody = null;
        var cqrs = new Mock<ICqrsDataProvider>();
        cqrs.Setup(p => p.SendAsync<DocumentReviewUserSetting>(
                "/api/UserSettingCqrs/GetByAppUserIdAndSettingName",
                HttpMethod.Get,
                null,
                It.IsAny<IReadOnlyDictionary<string, string?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((DocumentReviewUserSetting?)null);
        cqrs.Setup(p => p.SendAsync<object>("api/Documents/export", HttpMethod.Head, null, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());
        cqrs.Setup(p => p.SendAsync<DocumentReviewUserSetting>("/api/UserSetting", HttpMethod.Post,
                It.IsAny<object?>(), null, It.IsAny<CancellationToken>()))
            .Callback<string, HttpMethod, object?, IReadOnlyDictionary<string, string?>?, CancellationToken>((_, _, body, _, _) =>
                savedBody = body as DocumentReviewUserSetting)
            .ReturnsAsync(new DocumentReviewUserSetting { Id = Guid.NewGuid(), SettingName = "Documents.Overview.SavedView", SettingValue = "{}" });

        await using var context = await CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        var page = context.Render<DocumentsPage>();
        var instance = page.Instance;

        typeof(DocumentsPage).GetField("activeSavedViewKey", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(instance, "my-reviews");

        var save = typeof(DocumentsPage).GetMethod("SaveOperationalViewAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)save.Invoke(instance, null)!);

        cqrs.Verify(p => p.SendAsync<DocumentReviewUserSetting>("/api/UserSetting", HttpMethod.Post,
            It.IsAny<object?>(), null, It.IsAny<CancellationToken>()), Times.Once);
        Assert.NotNull(savedBody);
        Assert.Equal("Documents.Overview.SavedView", savedBody!.SettingName);
        Assert.Contains("my-reviews", savedBody.SettingValue, StringComparison.OrdinalIgnoreCase);
    }

    private static string Translate(BunitContext context, string key) =>
        context.Services.GetRequiredService<LanguageService>().T(key);

    /// <summary>Creates the real app service fixture with optional test service replacements.</summary>
    internal static async Task<BunitContext> CreateContext(string? role, Action<IServiceCollection>? configure = null)
    {
        var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["SignalR:BaseUrl"] = "https://localhost:5000",
            ["SignalR:Hubs:DocumentScanNotifications:Url"] = "/hubs/documents",
            ["SignalR:Hubs:DocumentScanNotifications:SubscribeMethod"] = "SubscribeToJob",
            ["SignalR:Hubs:DocumentScanNotifications:UnsubscribeMethod"] = "UnsubscribeFromJob",
            ["SignalR:Hubs:DocumentExtractionNotifications:Url"] = "/hubs/document-extractions",
            ["SignalR:Hubs:DocumentExtractionNotifications:SubscribeMethod"] = "SubscribeToJob",
            ["SignalR:Hubs:DocumentExtractionNotifications:UnsubscribeMethod"] = "UnsubscribeFromJob"
        });
        global::DocumentNavi.ServiceExtensions.ServiceRegistration.AddAppServices(builder);

        foreach (var descriptor in builder.Services)
        {
            if (descriptor.ServiceType != typeof(IJSRuntime) && descriptor.ServiceType != typeof(NavigationManager))
                context.Services.Add(descriptor);
        }

        var hub = new Mock<ISignalRHubClient>();
        hub.SetupGet(h => h.Name).Returns("test-hub");
        hub.SetupGet(h => h.Url).Returns("https://localhost/test-hub");
        hub.SetupGet(h => h.State).Returns(Microsoft.AspNetCore.SignalR.Client.HubConnectionState.Connected);
        hub.Setup(h => h.StartAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        hub.Setup(h => h.StopAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        hub.Setup(h => h.EnsureConnectedAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        hub.Setup(h => h.SubscribeAsync(It.IsAny<object?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        hub.Setup(h => h.UnsubscribeAsync(It.IsAny<object?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        hub.Setup(h => h.On(It.IsAny<string>(), It.IsAny<Type[]>(), It.IsAny<Func<object?[], Task>>())).Returns(Mock.Of<IDisposable>());
        hub.Setup(h => h.On<object>(It.IsAny<string>(), It.IsAny<Func<object, Task>>())).Returns(Mock.Of<IDisposable>());
        hub.Setup(h => h.On<object>(It.IsAny<string>(), It.IsAny<Action<object>>())).Returns(Mock.Of<IDisposable>());
        hub.Setup(h => h.InvokeAsync(It.IsAny<string>(), It.IsAny<object?[]>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        hub.Setup(h => h.InvokeAsync<object>(It.IsAny<string>(), It.IsAny<object?[]>(), It.IsAny<CancellationToken>()))
            .Returns(Task.FromResult<object?>(default));

        var manager = new Mock<ISignalRClientManager>();
        manager.Setup(m => m.GetHubAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>())).Returns(new ValueTask<ISignalRHubClient>(hub.Object));
        context.Services.AddSingleton(manager.Object);

        context.Services.ConfigureHttpClientDefaults(http =>
            http.ConfigureHttpClient(client => client.BaseAddress ??= new Uri("https://localhost/")));
        context.Services.AddHttpClient("AuthenticatedClient")
            .ConfigureHttpClient(client => client.BaseAddress ??= new Uri("https://localhost/"))
            .ConfigurePrimaryHttpMessageHandler(() => new AuthorizationCheckHandler());
        context.Services.AddScoped<TestSessionTokenProvider>();
        context.Services.AddScoped<IUserAccessTokenProvider>(sp => sp.GetRequiredService<TestSessionTokenProvider>());

        context.Services.AddSingleton<IOptions<DocumentUploadOptions>>(Options.Create(new DocumentUploadOptions()));
        configure?.Invoke(context.Services);

        var language = context.Services.GetRequiredService<LanguageService>();
        var setTenant = language.GetType().GetMethod("SetTenantId",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.NotNull(setTenant);
        setTenant.Invoke(language, ["DocumentNavi"]); // todo: Check tenant handling in the real app and remove this hack if possible.

        if (role is not null)
            await Authenticate(context, role);

        return context;
    }

    private sealed class AuthorizationCheckHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri?.AbsolutePath.EndsWith("/api/CurrentUserAuthorization/check-permission", StringComparison.OrdinalIgnoreCase) == true)
            {
                var isAdmin = request.Headers.Authorization is { Scheme: "Bearer", Parameter: { Length: > 0 } token }
                    && IsAdminToken(token);
                var payload = isAdmin
                    ? "{\"isAuthorized\":true,\"authorized\":true,\"hasPermission\":true,\"isAllowed\":true,\"result\":true,\"value\":true,\"permissionGranted\":true}"
                    : "{\"isAuthorized\":false,\"authorized\":false,\"hasPermission\":false,\"isAllowed\":false,\"result\":false,\"value\":false,\"permissionGranted\":false}";
                var response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(payload, Encoding.UTF8, "application/json")
                };

                return Task.FromResult(response);
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("null", Encoding.UTF8, "application/json")
            });
        }

        private static bool IsAdminToken(string token)
        {
            var parts = token.Split('.');
            if (parts.Length < 2) return false;
            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            try
            {
                var json = Encoding.UTF8.GetString(Convert.FromBase64String(payload));
                return json.Contains("\"role\":\"admin\"", StringComparison.OrdinalIgnoreCase)
                    || json.Contains("\"admin\"", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }

    private static async Task Authenticate(BunitContext context, string role)
    {
        static string Base64Url(string value) =>
            Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(value)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        var payload = System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["sub"] = "document-test-user",
            ["preferred_username"] = "document-tests",
            ["role"] = role,
            ["roles"] = new[] { role },
            ["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"] = role,
            ["realm_access"] = new { roles = new[] { role } },
            ["exp"] = 4102444800L
        });

        var token = $"{Base64Url("""{"alg":"none","typ":"JWT"}""")}.{Base64Url(payload)}.";
        context.Services.GetRequiredService<TestSessionTokenProvider>().Token = token;
        var currentUser = context.Services.GetRequiredService<CurrentUserService>();
        await currentUser.SetAuthenticatedAsync(token, token, "document-tests");
        Assert.True(currentUser.IsAuthenticated);
        Assert.True(await currentUser.IsInRole(role));
    }

    private sealed class TestSessionTokenProvider : IUserAccessTokenProvider
    {
        public string? Token { get; set; }

        public Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default) => Task.FromResult(Token);
    }
}
