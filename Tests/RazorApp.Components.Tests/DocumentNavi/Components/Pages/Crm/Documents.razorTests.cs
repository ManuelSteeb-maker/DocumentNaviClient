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
using System.Net.Http.Json;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Razor.Http;
using DocumentNavi.Models.Crm;
using DocumentGrid = Razor.Components.GenericGrid.GenericGrid<DocumentNavi.Models.Crm.DocumentMetadata>;
using DocumentsPage = global::DocumentNavi.Components.Pages.Crm.DocumentAi.Documents;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;

/// <summary>Tests document page rendering and workflows with framework components.</summary>
public sealed class DocumentsRazorTests
{
    /// <summary>Verifies admins get document grid actions and the persisted grid configuration.</summary>
    [Fact]
    public async Task Render_AdminPage_ShowsUploadAndCrudConfiguration()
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
        Assert.DoesNotContain("ApprovalStatus", templates.Keys);
        Assert.Null(typeof(DocumentMetadata).GetProperty("ApprovalStatus"));
    }

    /// <summary>The grid's create action opens the existing upload panel without a separate toolbar trigger.</summary>
    [Fact]
    public async Task GridCreate_OpensDocumentUploadAndKeepsFolderActions()
    {
        await using var context = await CreateContext(role: "admin");
        context.ComponentFactories.AddStub<JobUpdatePanel>();
        var page = context.Render<DocumentsPage>();
        var grid = page.FindComponent<DocumentGrid>().Instance;
        var uploader = page.FindComponent<DocumentUpload<DocumentMetadata>>().Instance;

        Assert.True(grid.EnableActionHeaderClick);
        Assert.True(grid.ShowActionHeaderButtonWithTemplate);
        Assert.True(grid.OnActionHeaderClick.HasDelegate);
        Assert.NotNull(grid.ActionHeaderTemplate);
        Assert.False(uploader.ShowSidePanelTrigger);
        Assert.Equal(DocumentUploadRenderMode.SidePanel, uploader.Mode);
        Assert.True(uploader.AllowMultiple);
        Assert.True(uploader.ShowScanOnUploadToggle);
        Assert.Equal("api/Documents/upload/bulk", uploader.UploadRequest.Endpoint);
        Assert.True(uploader.OnBulkUploaded.HasDelegate);
        Assert.True(uploader.OnCompleted.HasDelegate);
        Assert.Empty(page.FindAll(".document-upload-sidepanel-trigger"));
        Assert.DoesNotContain("is-open", page.Find("aside.document-upload-sidepanel").ClassName);
        Assert.Single(page.FindAll(".action-column-header-button"));
        Assert.Single(page.FindComponents<MudMenu>().Where(menu => menu.Instance.Icon == Icons.Material.Filled.FilterAlt));
        Assert.Single(page.FindComponents<MudMenu>().Where(menu => menu.Instance.Icon == Icons.Material.Filled.DriveFileMove));

        await page.Find(".action-column-header-button").ClickAsync(new());
        page.WaitForAssertion(() => Assert.Contains("is-open", page.Find("aside.document-upload-sidepanel").ClassName));
        Assert.True(page.Find("input[type=file]").HasAttribute("multiple"));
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
            { Id = document.Id, ProcessingStatus = DocumentProcessingStatus.Failed, LastFailedStep = DocumentPipelineStep.Analysis });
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
        Assert.Equal(DocumentPipelineStep.Analysis, document.LastFailedStep);
        Assert.DoesNotContain("RAW PROGRESS", page.Markup);
        Assert.Contains("documents.batch.analysis_failed", page.Markup);
        cqrs.Verify(p => p.SendAsync<ReadDocumentBatchStatusDto>(It.Is<string>(e => e.Contains("api/DocumentBatch/")), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        cqrs.Verify(p => p.SendAsync<List<ReadDocumentProcessingStepDto>>(It.IsAny<string>(), It.IsAny<HttpMethod>(),
            It.IsAny<object>(), It.IsAny<IReadOnlyDictionary<string, string?>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>The real document grid renders processing, confidence and failed-stage cell templates.</summary>
    [Fact]
    public async Task RealGrid_RendersIndicatorCellTemplates()
    {
        var document = new DocumentMetadata
        {
            Id = Guid.NewGuid(),
            Title = "indicator-document",
            ClassificationCategoryName = "Invoices",
            ProcessingStatus = DocumentProcessingStatus.Failed,
            LastFailedStep = DocumentPipelineStep.Analysis,
            ClassificationConfidence = 0.65m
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
        Assert.Single(page.FindComponents<StatusChip>());
        var confidence = Assert.Single(page.FindComponents<ConfidenceIndicator>());
        Assert.Equal(0.65m, confidence.Instance.Value);
        Assert.Equal(ConfidenceIndicatorVariant.Bar, confidence.Instance.Variant);
        Assert.Contains("Invoices", page.Markup);
        Assert.Equal("Documents.LastFailedStep", typeof(DocumentMetadata).GetProperty(nameof(DocumentMetadata.LastFailedStep))!
            .GetCustomAttribute<GridColumnAttribute>()!.DisplayName);
        Assert.True(typeof(DocumentMetadata).GetProperty(nameof(DocumentMetadata.LastFailedStep))!
            .GetCustomAttribute<GridColumnAttribute>()!.Visible);
        Assert.Equal(typeof(DocumentPipelineStep), Nullable.GetUnderlyingType(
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

    /// <summary>Verifies the document metadata endpoint receives only its supported search filter.</summary>
    [Fact]
    public async Task BuildDocumentGridEndpoint_IncludesOnlySupportedMetadataSearch()
    {
        await using var context = await CreateContext(role: "admin");
        var page = context.Render<DocumentsPage>();
        var instance = page.Instance;

        typeof(DocumentsPage).GetField("operationalSearchText", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(instance, "iban de");

        var endpoint = (string)typeof(DocumentsPage).GetMethod("BuildDocumentGridEndpoint", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(instance, null)!;

        Assert.StartsWith("api/Documents?", endpoint, StringComparison.Ordinal);
        Assert.Contains("globalFilter=iban%20de", endpoint, StringComparison.Ordinal);
        Assert.DoesNotContain("approvalStatus=", endpoint, StringComparison.Ordinal);
        Assert.DoesNotContain("assigneeUserId=", endpoint, StringComparison.Ordinal);
        Assert.DoesNotContain("from=", endpoint, StringComparison.Ordinal);
        Assert.DoesNotContain("to=", endpoint, StringComparison.Ordinal);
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

    /// <summary>Single and bulk assignment menus expand folders, search full paths, and retain unassignment.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FolderAssignmentPicker_ExpandsSearchesAndAssigns(bool bulk)
    {
        var root = Guid.NewGuid();
        var child = Guid.NewGuid();
        var other = Guid.NewGuid();
        var document = new DocumentMetadata { Id = Guid.NewGuid(), Title = "picker-document" };
        var handler = new FolderHandler
        {
            Folders = [new { id = root, name = "Root", parentId = (Guid?)null, path = "Root" },
                new { id = child, name = "Child", parentId = (Guid?)root, path = "Root / Child" },
                new { id = other, name = "Other", parentId = (Guid?)null, path = "Other" }]
        };
        var data = new Mock<IGridDataProvider>();
        data.Setup(p => p.FetchAsync<DocumentMetadata>(It.IsAny<string>(), It.IsAny<GridQuery>()))
            .ReturnsAsync(new GridResponse<DocumentMetadata> { Items = [document], Total = 1 });
        await using var context = await FolderContext(handler, services => services.AddSingleton(data.Object));
        context.ComponentFactories.AddStub<JobUpdatePanel>();
        var popovers = context.Render<MudPopoverProvider>();
        var page = context.Render<DocumentsPage>();
        page.WaitForAssertion(() => Assert.Contains("picker-document", page.Markup));
        if (bulk)
        {
            typeof(DocumentsPage).GetField("selectedDocuments", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(page.Instance, new[] { document });
            page.Render();
        }

        var menuIcon = bulk ? Icons.Material.Filled.DriveFileMove : Icons.Material.Filled.Folder;
        var menu = page.FindComponents<MudMenu>().Single(m => m.Instance.Icon == menuIcon);
        await menu.InvokeAsync(() => menu.Instance.OpenMenuAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
        popovers.WaitForAssertion(() => Assert.Contains("Root", popovers.Markup));
        Assert.DoesNotContain("Child", popovers.Markup);
        popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.Expand")} Root']").Click();
        Assert.Contains("Child", popovers.Markup);
        popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.Collapse")} Root']").Click();
        Assert.DoesNotContain("Child", popovers.Markup);
        popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.Expand")} Root']").Click();
        await popovers.FindAll(".mud-menu-item").Single(item => item.TextContent.Trim() == "Child").ClickAsync(new());
        page.WaitForAssertion(() => Assert.Equal(child, document.FolderId));
        Assert.Equal(child, handler.Requests.Last(r => r.Method == HttpMethod.Put).Body!.Value.GetProperty("folderId").GetGuid());

        menu = page.FindComponents<MudMenu>().Single(m => m.Instance.Icon == menuIcon);
        await menu.InvokeAsync(() => menu.Instance.OpenMenuAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
        popovers.WaitForAssertion(() => Assert.DoesNotContain("Child", popovers.Markup));
        var search = popovers.Find("input[type=search]");
        search.Input("cHiLd");
        Assert.Contains("Root / Child", popovers.Markup);
        Assert.DoesNotContain(">Other<", popovers.Markup);
        search.Input("not found");
        Assert.Contains(Translate(context, "Documents.Folders.NoSearchResults"), popovers.Markup);
        search.Input("root / child");
        await popovers.FindAll(".mud-menu-item").Single(item => item.TextContent.Trim() == "Root / Child").ClickAsync(new());
        page.WaitForAssertion(() => Assert.Equal(child, document.FolderId));
        Assert.Equal(child, handler.Requests.Last(r => r.Method == HttpMethod.Put).Body!.Value.GetProperty("folderId").GetGuid());

        menu = page.FindComponents<MudMenu>().Single(m => m.Instance.Icon == menuIcon);
        await menu.InvokeAsync(() => menu.Instance.OpenMenuAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
        popovers.WaitForAssertion(() => Assert.Equal("", popovers.Find("input[type=search]").GetAttribute("value") ?? ""));
        await popovers.FindAll(".mud-menu-item").Single(item => item.TextContent.Trim() == Translate(context, "Documents.Folders.Unassigned")).ClickAsync(new());
        page.WaitForAssertion(() => Assert.Null(document.FolderId));
        Assert.Equal(JsonValueKind.Null, handler.Requests.Last(r => r.Method == HttpMethod.Put).Body!.Value.GetProperty("folderId").ValueKind);
    }

    /// <summary>Folders are loaded independently of the unfiltered document grid, including empty children.</summary>
    [Fact]
    public async Task Folders_RenderAndExpandWithoutChangingGridQuery()
    {
        var root = Guid.NewGuid();
        var child = Guid.NewGuid();
        var handler = new FolderHandler { Folders = [new { id = root, name = "Root", parentId = (Guid?)null, path = "/Root" }, new { id = child, name = "Empty", parentId = (Guid?)root, path = "/Root/Empty" }] };
        await using var context = await FolderContext(handler);
        var page = context.Render<DocumentsPage>();
        var popovers = await OpenFolderMenuAsync(context, page);
        Assert.Empty(page.FindAll($"aside[aria-label='{Translate(context, "Documents.Folders.Title")}']"));
        Assert.Contains("Root", popovers.Markup);
        Assert.DoesNotContain("Empty", popovers.Markup);
        popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.Expand")} Root']").Click();
        Assert.Contains("Empty", popovers.Markup);
        popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.Collapse")} Root']").Click();
        Assert.DoesNotContain("Empty", popovers.Markup);
        var grid = page.FindComponent<DocumentGrid>().Instance;
        Assert.Equal("api/Documents", grid.ApiEndpoint);
        Assert.True(grid.EnableSelectionColumn);
        Assert.True(grid.EnableRowExpansion);
        Assert.Contains(nameof(DocumentMetadata.Title), grid.CellTemplates!.Keys);
        Assert.Null(typeof(DocumentMetadata).GetProperty("FolderPath"));
    }

    /// <summary>The tree selects server-side folder scope without changing the document endpoint.</summary>
    [Fact]
    public async Task FolderFilter_OffersExactDescendantUnassignedAndAllScopes()
    {
        var root = Guid.NewGuid();
        var handler = new FolderHandler { Folders = [new { id = root, name = "Root", parentId = (Guid?)null, path = "/Root" }] };
        var data = new Mock<IGridDataProvider>();
        data.Setup(p => p.FetchAsync<DocumentMetadata>(It.IsAny<string>(), It.IsAny<GridQuery>()))
            .ReturnsAsync(new GridResponse<DocumentMetadata>());
        await using var context = await FolderContext(handler, services => services.AddSingleton(data.Object));
        var page = context.Render<DocumentsPage>();
        var popovers = await OpenFolderMenuAsync(context, page);
        popovers.FindAll("button").Single(button => button.TextContent.Trim() == "Root").Click();
        var grid = page.FindComponent<DocumentGrid>().Instance;
        Assert.Equal(root.ToString(), grid.FixedColumnFilters["documentFolderScope"]);
        Assert.Equal("false", grid.FixedColumnFilters["documentFolderIncludeDescendants"]);
        var descendant = popovers.FindAll("label").Single(label => label.TextContent.Contains(Translate(context, "Documents.Folders.IncludeDescendants"))).QuerySelector("input")!;
        await descendant.ChangeAsync(new ChangeEventArgs { Value = true });
        page.WaitForAssertion(() => Assert.Equal("true", grid.FixedColumnFilters["documentFolderIncludeDescendants"]));
        page.WaitForAssertion(() => data.Verify(provider => provider.FetchAsync<DocumentMetadata>("api/Documents",
            It.Is<GridQuery>(query => query.Page == 1 && query.ColumnFilter.ContainsKey("documentFolderScope") &&
                query.ColumnFilter.ContainsKey("documentFolderIncludeDescendants") &&
                query.ColumnFilter["documentFolderScope"] == root.ToString() && query.ColumnFilter["documentFolderIncludeDescendants"] == "true")), Times.AtLeastOnce));
        await popovers.FindAll(".mud-menu-item").Single(item => item.TextContent.Trim() == Translate(context, "Documents.Folders.Unassigned")).ClickAsync(new());
        page.WaitForAssertion(() => Assert.Equal("unassigned", grid.FixedColumnFilters["documentFolderScope"]));
        var menu = page.FindComponents<MudMenu>().Single(m => m.Instance.Icon == Icons.Material.Filled.FilterAlt);
        await menu.InvokeAsync(() => menu.Instance.OpenMenuAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
        await popovers.FindAll(".mud-menu-item").Single(item => item.TextContent.Trim() == Translate(context, "Documents.Folders.All")).ClickAsync(new());
        page.WaitForAssertion(() => Assert.Empty(grid.FixedColumnFilters));
        Assert.Equal("api/Documents", grid.ApiEndpoint);
    }

    /// <summary>Folder creation trims the name and sends only the expected parent and name.</summary>
    [Fact]
    public async Task FolderCreate_ValidatesAndPostsContract()
    {
        var root = Guid.NewGuid();
        var handler = new FolderHandler { Folders = [new { id = root, name = "Root", parentId = (Guid?)null, path = "/Root" }] };
        await using var context = await FolderContext(handler);
        var page = context.Render<DocumentsPage>();
        var popovers = await OpenFolderMenuAsync(context, page);
        popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.CreateChild")} Root']").Click();
        Assert.NotNull(popovers.Find("ul ul #folder-name"));
        popovers.Find("#folder-name").Input("   ");
        await popovers.Find("#folder-name").KeyDownAsync(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter" });
        Assert.DoesNotContain(handler.Requests, r => r.Method == HttpMethod.Post);
        Assert.Contains(Translate(context, "Documents.Folders.InvalidName"), popovers.Markup);
        popovers.Find("#folder-name").Input("  Invoices  ");
        await popovers.Find("#folder-name").KeyDownAsync(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter" });
        var write = Assert.Single(handler.Requests.Where(r => r.Method == HttpMethod.Post));
        Assert.Equal("/api/DocumentFolders", write.Path);
        Assert.Equal("Invoices", write.Body!.Value.GetProperty("name").GetString());
        Assert.Equal(root, write.Body.Value.GetProperty("parentId").GetGuid());
        Assert.Equal(2, write.Body.Value.EnumerateObject().Count());
    }

    /// <summary>Root creation and renaming can be cancelled inline, and root creation can be confirmed by its button.</summary>
    [Fact]
    public async Task FolderEditor_CancelsDraftsAndCreatesRootInline()
    {
        var root = Guid.NewGuid();
        var handler = new FolderHandler { Folders = [new { id = root, name = "Root", parentId = (Guid?)null, path = "/Root" }] };
        await using var context = await FolderContext(handler);
        var page = context.Render<DocumentsPage>();
        var popovers = await OpenFolderMenuAsync(context, page);
        popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.CreateRoot")}']").Click();
        popovers.Find("#folder-name").Input("Discard");
        await popovers.Find("#folder-name").KeyDownAsync(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Escape" });
        Assert.Empty(popovers.FindAll("#folder-name"));
        Assert.DoesNotContain(handler.Requests, r => r.Method == HttpMethod.Post);

        popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.Edit")} Root']").Click();
        popovers.Find("#folder-name").Input("Discard rename");
        popovers.Find($"button[aria-label='{Translate(context, "Common.Cancel")}']").Click();
        Assert.Empty(popovers.FindAll("#folder-name"));
        Assert.DoesNotContain(handler.Requests, r => r.Method == HttpMethod.Put);

        popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.CreateRoot")}']").Click();
        popovers.Find("#folder-name").Input("New root");
        await popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.Save")}']").ClickAsync(new());
        var write = Assert.Single(handler.Requests, r => r.Method == HttpMethod.Post);
        Assert.Equal("New root", write.Body!.Value.GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, write.Body.Value.GetProperty("parentId").ValueKind);
    }

    /// <summary>Failed inline saves retain the draft for retry, and closing the menu discards a draft.</summary>
    [Fact]
    public async Task FolderEditor_FailureAndMenuClosureHandleDraft()
    {
        var root = Guid.NewGuid();
        var handler = new FolderHandler { Folders = [new { id = root, name = "Root", parentId = (Guid?)null, path = "/Root" }], WriteStatus = HttpStatusCode.Forbidden };
        await using var context = await FolderContext(handler);
        var page = context.Render<DocumentsPage>();
        var popovers = await OpenFolderMenuAsync(context, page);
        popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.Edit")} Root']").Click();
        popovers.Find("#folder-name").Input("Renamed");
        await popovers.Find("#folder-name").KeyDownAsync(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter" });
        Assert.Equal("Renamed", popovers.Find("#folder-name").GetAttribute("value"));
        Assert.Contains(Translate(context, "Documents.Folders.SaveError"), popovers.Markup);
        handler.WriteStatus = HttpStatusCode.NoContent;
        await popovers.Find("#folder-name").KeyDownAsync(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Enter" });
        Assert.Equal(2, handler.Requests.Count(r => r.Method == HttpMethod.Put));
        Assert.Empty(popovers.FindAll("#folder-name"));

        popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.CreateRoot")}']").Click();
        var menu = page.FindComponents<MudMenu>().Single(m => m.Instance.Icon == Icons.Material.Filled.FilterAlt);
        await menu.InvokeAsync(() => menu.Instance.CloseMenuAsync());
        await menu.InvokeAsync(() => menu.Instance.OpenMenuAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
        Assert.Empty(popovers.FindAll("#folder-name"));
    }

    /// <summary>Deleting a non-empty folder is blocked; deleting a leaf requires confirmation.</summary>
    [Fact]
    public async Task FolderDelete_UsesTreeActionsAndConfirmation()
    {
        var root = Guid.NewGuid();
        var child = Guid.NewGuid();
        var handler = new FolderHandler { Folders = [new { id = root, name = "Root", parentId = (Guid?)null, path = "/Root" }, new { id = child, name = "Child", parentId = (Guid?)root, path = "/Root/Child" }] };
        await using var context = await FolderContext(handler);
        var dialogs = context.Render<MudDialogProvider>();
        var page = context.Render<DocumentsPage>();
        var popovers = await OpenFolderMenuAsync(context, page);
        await popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.Delete")} Root']").ClickAsync(new());
        Assert.Contains(Translate(context, "Documents.Folders.NotEmpty"), popovers.Markup);
        Assert.DoesNotContain(handler.Requests, r => r.Method == HttpMethod.Delete);
        popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.Expand")} Root']").Click();
        var deleting = popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.Delete")} Child']").ClickAsync(new());
        dialogs.WaitForAssertion(() => Assert.NotEmpty(dialogs.FindAll(".mud-dialog")));
        dialogs.FindAll("button").Single(b => b.TextContent.Trim() == Translate(context, "Documents.Folders.Delete")).Click();
        await deleting;
        var write = Assert.Single(handler.Requests, r => r.Method == HttpMethod.Delete);
        Assert.Equal($"/api/DocumentFolders/{child}", write.Path);
    }

    /// <summary>Moves exclude descendants, and conflicts are not mistaken for successful no-content writes.</summary>
    [Fact]
    public async Task FolderMoveAndDelete_RejectInvalidMoveAndConflict()
    {
        var root = Guid.NewGuid();
        var child = Guid.NewGuid();
        var handler = new FolderHandler { Folders = [new { id = root, name = "Root", parentId = (Guid?)null, path = "/Root" }, new { id = child, name = "Child", parentId = (Guid?)root, path = "/Root/Child" }], WriteStatus = HttpStatusCode.Conflict };
        await using var context = await FolderContext(handler);
        var page = context.Render<DocumentsPage>();
        var popovers = await OpenFolderMenuAsync(context, page);
        popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.Edit")} Root']").Click();
        Assert.DoesNotContain(popovers.FindAll("#folder-parent option"), option => option.GetAttribute("value") == child.ToString());
        typeof(DocumentsPage).GetField("folderParent", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(page.Instance, child.ToString());
        await InvokePageAsync(page, "SaveFolderAsync");
        Assert.Equal("Documents.Folders.InvalidMove", typeof(DocumentsPage).GetField("folderError", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(page.Instance));
        Assert.DoesNotContain(handler.Requests, r => r.Method == HttpMethod.Put);
        var send = typeof(DocumentsPage).GetMethod("SendFolderWriteAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var result = await page.InvokeAsync(() => (Task<bool>)send.Invoke(page.Instance, [HttpMethod.Delete, $"api/DocumentFolders/{child}", null])!);
        Assert.False(result);
        Assert.Equal("Documents.Folders.NotEmpty", typeof(DocumentsPage).GetField("folderError", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(page.Instance));
    }

    /// <summary>Editing a folder submits its renamed value and new parent to the folder endpoint.</summary>
    [Fact]
    public async Task FolderEdit_RenamesAndMoves()
    {
        var id = Guid.NewGuid();
        var parent = Guid.NewGuid();
        var handler = new FolderHandler
        {
            Folders = [new { id, name = "Old", parentId = (Guid?)null, path = "/Old" }, new { id = parent, name = "Target", parentId = (Guid?)null, path = "/Target" }]
        };
        await using var context = await FolderContext(handler);
        var page = context.Render<DocumentsPage>();
        var popovers = await OpenFolderMenuAsync(context, page);
        popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.Edit")} Old']").Click();
        popovers.Find("#folder-name").Input(" New ");
        popovers.Find("#folder-parent").Change(parent.ToString());
        await popovers.Find($"button[aria-label='{Translate(context, "Documents.Folders.Save")}']").ClickAsync(new());
        var write = Assert.Single(handler.Requests.Where(r => r.Method == HttpMethod.Put));
        Assert.Equal($"/api/DocumentFolders/{id}", write.Path);
        Assert.Equal("New", write.Body!.Value.GetProperty("name").GetString());
        Assert.Equal(parent, write.Body.Value.GetProperty("parentId").GetGuid());
        Assert.True(handler.Requests.Count(r => r.Method == HttpMethod.Get) >= 2);
    }

    /// <summary>Failures remain retryable and unknown assignments never display as unassigned.</summary>
    [Fact]
    public async Task FolderLoadFailure_AndAssignmentUseExplicitHttpStatus()
    {
        var id = Guid.NewGuid();
        var unknown = Guid.NewGuid();
        var handler = new FolderHandler { ReadStatus = HttpStatusCode.Forbidden };
        await using var context = await FolderContext(handler);
        var page = context.Render<DocumentsPage>();
        page.WaitForAssertion(() => Assert.Contains(Translate(context, "Documents.Folders.LoadError"), page.Markup));
        handler.ReadStatus = HttpStatusCode.OK;
        handler.Folders = [new { id, name = "Root", parentId = (Guid?)null, path = "/Root" }];
        await InvokePageAsync(page, "ReloadFoldersAsync");
        var document = new DocumentMetadata { Id = Guid.NewGuid(), FolderId = unknown };
        var path = typeof(DocumentsPage).GetMethod("FolderPath", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Assert.Contains(unknown.ToString(), (string)path.Invoke(page.Instance, [document])!);
        await InvokePageAsync(page, "AssignFolderAsync", document, id.ToString());
        var write = Assert.Single(handler.Requests.Where(r => r.Method == HttpMethod.Put));
        Assert.Equal($"/api/Documents/{document.Id}/folder", write.Path);
        Assert.Equal(id, write.Body!.Value.GetProperty("folderId").GetGuid());
        Assert.Equal(id, document.FolderId);
        await InvokePageAsync(page, "AssignFolderAsync", document, "");
        Assert.Null(document.FolderId);
        Assert.Equal(JsonValueKind.Null, handler.Requests.Last(r => r.Method == HttpMethod.Put).Body!.Value.GetProperty("folderId").ValueKind);
    }

    /// <summary>A rejected assignment preserves the previous folder; retry and server validation remain visible.</summary>
    [Fact]
    public async Task FolderAssignment_RejectionPreservesOriginalAndAllowsRetry()
    {
        var target = Guid.NewGuid();
        var handler = new FolderHandler
        {
            Folders = [new { id = target, name = "Root", parentId = (Guid?)null, path = "/Root" }],
            WriteStatus = HttpStatusCode.BadRequest,
            ErrorBody = """{"code":"InvalidParent"}"""
        };
        await using var context = await FolderContext(handler);
        var page = context.Render<DocumentsPage>();
        WaitForFolders(page);
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        await InvokePageAsync(page, "AssignFolderAsync", document, target.ToString());
        Assert.Null(document.FolderId);
        Assert.Equal("Documents.Folders.InvalidParent", typeof(DocumentsPage).GetField("folderError", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(page.Instance));
        handler.WriteStatus = HttpStatusCode.NoContent;
        await InvokePageAsync(page, "AssignFolderAsync", document, target.ToString());
        Assert.Equal(target, document.FolderId);
    }

    /// <summary>Bulk assignment writes each selected document and supports removing assignments.</summary>
    [Fact]
    public async Task FolderBulkAssignment_UpdatesSelectedDocuments()
    {
        var target = Guid.NewGuid();
        var handler = new FolderHandler { Folders = [new { id = target, name = "Root", parentId = (Guid?)null, path = "/Root" }] };
        await using var context = await FolderContext(handler);
        var page = context.Render<DocumentsPage>();
        WaitForFolders(page);
        var documents = new[] { new DocumentMetadata { Id = Guid.NewGuid() }, new DocumentMetadata { Id = Guid.NewGuid() } };
        typeof(DocumentsPage).GetField("selectedDocuments", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(page.Instance, documents);
        await InvokePageAsync(page, "AssignSelectedFoldersAsync", target.ToString());
        Assert.All(documents, document => Assert.Equal(target, document.FolderId));
        Assert.Equal(2, handler.Requests.Count(request => request.Method == HttpMethod.Put));
        Assert.All(handler.Requests.Where(request => request.Method == HttpMethod.Put), request =>
            Assert.Equal(target, request.Body!.Value.GetProperty("folderId").GetGuid()));
    }

    /// <summary>A partial bulk failure preserves failed assignments while successful writes remain applied.</summary>
    [Fact]
    public async Task FolderBulkAssignment_PartialFailurePreservesFailedDocument()
    {
        var target = Guid.NewGuid();
        var failed = new DocumentMetadata { Id = Guid.NewGuid() };
        var succeeded = new DocumentMetadata { Id = Guid.NewGuid() };
        var handler = new FolderHandler
        {
            Folders = [new { id = target, name = "Root", parentId = (Guid?)null, path = "/Root" }],
            RejectedPath = $"/api/Documents/{failed.Id}/folder"
        };
        await using var context = await FolderContext(handler);
        var page = context.Render<DocumentsPage>();
        WaitForFolders(page);
        typeof(DocumentsPage).GetField("selectedDocuments", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(page.Instance, new[] { failed, succeeded });
        await InvokePageAsync(page, "AssignSelectedFoldersAsync", target.ToString());
        Assert.Null(failed.FolderId);
        Assert.Equal(target, succeeded.FolderId);
        Assert.Equal("Documents.Folders.SaveError", typeof(DocumentsPage).GetField("folderError", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(page.Instance));
        handler.RejectedPath = null;
        await InvokePageAsync(page, "AssignFolderAsync", failed, target.ToString());
        Assert.Equal(target, failed.FolderId);
    }

    private static Task InvokePageAsync(IRenderedComponent<DocumentsPage> page, string method, params object?[] arguments) =>
        page.InvokeAsync(() => (Task)typeof(DocumentsPage).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(page.Instance, arguments)!);

    private static async Task<IRenderedComponent<MudPopoverProvider>> OpenFolderMenuAsync(BunitContext context, IRenderedComponent<DocumentsPage> page)
    {
        var popovers = context.Render<MudPopoverProvider>();
        WaitForFolders(page);
        var menu = page.FindComponents<MudMenu>().Single(m => m.Instance.Icon == Icons.Material.Filled.FilterAlt);
        await menu.InvokeAsync(() => menu.Instance.OpenMenuAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
        return popovers;
    }

    private static void WaitForFolders(IRenderedComponent<DocumentsPage> page) =>
        page.WaitForAssertion(() => Assert.True((bool)typeof(DocumentsPage).GetField("foldersAvailable", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(page.Instance)!));

    private static Task<BunitContext> FolderContext(FolderHandler handler, Action<IServiceCollection>? configure = null) =>
        CreateContext("admin", services =>
        {
            services.AddSingleton(Mock.Of<ICqrsDataProvider>());
            services.AddScoped(sp => new UserAuthenticatedHttpClient(
                new HttpClient(handler) { BaseAddress = new Uri("https://localhost/") }, sp.GetRequiredService<CurrentUserService>()));
            configure?.Invoke(services);
        });

    private sealed class FolderHandler : HttpMessageHandler
    {
        public object[] Folders { get; set; } = [];
        public HttpStatusCode ReadStatus { get; set; } = HttpStatusCode.OK;
        public HttpStatusCode WriteStatus { get; set; } = HttpStatusCode.NoContent;
        public string ErrorBody { get; set; } = "";
        public string? RejectedPath { get; set; }
        public List<(HttpMethod Method, string Path, JsonElement? Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            JsonElement? body = request.Content is null ? null : JsonDocument.Parse(await request.Content.ReadAsStringAsync(cancellationToken)).RootElement.Clone();
            Requests.Add((request.Method, request.RequestUri!.AbsolutePath, body));
            return request.Method == HttpMethod.Get
                ? new HttpResponseMessage(ReadStatus) { Content = JsonContent.Create(Folders) }
                : new HttpResponseMessage(request.RequestUri.AbsolutePath == RejectedPath ? HttpStatusCode.Forbidden : WriteStatus) { Content = new StringContent(ErrorBody) };
        }
    }

    /// <summary>Creates the real app service fixture, anonymous by default, with optional test service replacements.</summary>
    internal static async Task<BunitContext> CreateContext(string? role = null, Action<IServiceCollection>? configure = null)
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

        global::RazorApp.Components.Tests.Support.TestAuthorizationBackend.Register(context.Services, role);

        context.Services.AddSingleton<IOptions<DocumentUploadOptions>>(Options.Create(new DocumentUploadOptions()));
        context.Services.AddScoped(sp => new UserAuthenticatedHttpClient(
            new HttpClient(new FolderHandler()) { BaseAddress = new Uri("https://localhost/") }, sp.GetRequiredService<CurrentUserService>()));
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
        context.Services.GetRequiredService<global::RazorApp.Components.Tests.Support.TestAuthorizationBackend>().Token = token;
        var currentUser = context.Services.GetRequiredService<CurrentUserService>();
        await currentUser.SetAuthenticatedAsync(token, token, "document-tests");
        Assert.True(currentUser.IsAuthenticated);
        Assert.True(await currentUser.IsInRole(role));
    }
}
