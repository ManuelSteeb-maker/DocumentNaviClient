using System.Reflection;
using System.Text.Json;
using Bunit;
using DocumentNavi.Models.Crm;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using Razor.Components.GenericGrid;
using Razor.Cqrs;
using Razor.Crud;
using Razor.Grid;
using Razor.Http;
using Razor.Services;
using RazorApp.Components.Tests.Support;
using Page = global::DocumentNavi.Components.Pages.Crm.DocumentAi.DocumentInvoiceOverview;
using InvoiceGrid = Razor.Components.GenericGrid.GenericGrid<DocumentNavi.Models.Crm.ReadDocumentInvoiceOverviewDto>;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;

/// <summary>Regression checks for tenant-scoped invoice evidence presentation and framework query forwarding.</summary>
public sealed class DocumentInvoiceOverviewRazorTests
{
    /// <summary>Unauthenticated users, non-admins and admins without read permission cannot fetch invoice data.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("viewer")]
    [InlineData("admin")]
    public async Task MissingAccess_DoesNotCreateGrid(string? role)
    {
        var data = Data([]);
        await using var context = await DocumentsRazorTests.CreateContext(role, s => s.AddSingleton(data.Object));
        var page = context.Render<Page>();
        Assert.Empty(page.FindComponents<InvoiceGrid>());
        Assert.Contains(T(context, "Documents.Error.Authorization"), page.Markup);
        data.Verify(p => p.FetchAsync<ReadDocumentInvoiceOverviewDto>(It.IsAny<string>(), It.IsAny<GridQuery>()), Times.Never);
    }

    /// <summary>The registered route and navigation remain admin-only, read-only and scoped by the backend session.</summary>
    [Fact]
    public async Task Grid_UsesOverviewEndpointWithoutTenantSelectorOrMutationActions()
    {
        var data = Data([]);
        await using var context = await Context(data);
        var page = context.Render<Page>();
        var grid = page.FindComponent<InvoiceGrid>().Instance;
        Assert.Equal("/crm/documents/invoices", typeof(Page).GetCustomAttribute<RouteAttribute>()!.Template);
        Assert.Equal("admin", typeof(Page).GetCustomAttribute<AuthorizeAttribute>()!.Roles);
        Assert.Equal("api/DocumentInvoiceCandidates/overview", grid.ApiEndpoint);
        Assert.False(grid.EnableEditAction);
        Assert.False(grid.EnableDeleteAction);
        Assert.False(grid.EnableInlineEdit);
        Assert.Contains(T(context, "Documents.InvoiceOverview.ExistingCandidatesOnly"), page.Markup);
        Assert.Contains(T(context, "Documents.InvoiceOverview.EvidenceOnly"), page.Markup);
        Assert.Contains(T(context, "Documents.InvoiceOverview.DirectionNotVerified"), page.Markup);
        page.WaitForAssertion(() => data.Verify(p => p.FetchAsync<ReadDocumentInvoiceOverviewDto>(
            "api/DocumentInvoiceCandidates/overview", It.Is<GridQuery>(q => q.Page == 1 && q.PageSize <= 200 && !q.ColumnFilter.ContainsKey("tenantId"))), Times.AtLeastOnce));
    }

    /// <summary>Pending and stale values are explicit; unknown direction does not assign a counterparty.</summary>
    [Theory]
    [InlineData(DocumentInvoiceKind.Unknown, DocumentInvoiceCandidateStatus.Pending, false)]
    [InlineData(DocumentInvoiceKind.Incoming, DocumentInvoiceCandidateStatus.Pending, false)]
    [InlineData(DocumentInvoiceKind.Outgoing, DocumentInvoiceCandidateStatus.Validated, true)]
    public async Task Rows_PreserveEvidenceWarnings(DocumentInvoiceKind kind, DocumentInvoiceCandidateStatus status, bool stale)
    {
        var row = new ReadDocumentInvoiceOverviewDto
        {
            Id = Guid.NewGuid(), DocumentId = Guid.NewGuid(), Kind = kind, Status = status,
            InvoiceNumber = "INV-evidence", IssuerName = "Issuer-evidence", RecipientName = "Recipient-evidence",
            GrossAmount = 12.34m, Currency = "EUR", RequiresSourceReconciliation = stale
        };
        await using var context = await Context(Data([row]));
        var page = context.Render<Page>();
        page.WaitForAssertion(() => Assert.Contains("INV-evidence", page.Markup));
        Assert.Contains(T(context, $"Documents.InvoiceOverview.Direction.{kind}"), page.Markup);
        Assert.Contains(T(context, $"Documents.InvoiceOverview.Status.{status}"), page.Markup);
        Assert.Contains(T(context, "Documents.InvoiceOverview.Unknown"), page.Markup);
        if (stale)
            Assert.Contains(T(context, "Documents.InvoiceOverview.StaleEvidence"), page.Markup);
        else if (status == DocumentInvoiceCandidateStatus.Pending)
            Assert.Contains(T(context, "Documents.InvoiceOverview.UnvalidatedAmount"), page.Markup);
        if (kind == DocumentInvoiceKind.Unknown)
            Assert.DoesNotContain(T(context, "Documents.InvoiceOverview.ReportedCounterparty"), page.Markup);
        else
            Assert.Contains(T(context, "Documents.InvoiceOverview.ReportedCounterparty"), page.Markup);
        Assert.Contains(page.FindComponents<MudButton>(), button => button.Markup.Contains(T(context, "Documents.InvoiceOverview.OpenDocument")));
    }

    /// <summary>Backend dates, nullable amounts, enum values and both source-review states deserialize independently.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Contract_DeserializesNullableCalendarDatesAndEnums(bool reviewed)
    {
        var row = JsonSerializer.Deserialize<ReadDocumentInvoiceOverviewDto>($$"""
            {"kind":"Unknown","status":"Pending","invoiceDate":"2026-12-13","dueDate":null,
             "grossAmount":null,"currency":null,"sourceApprovalStatus":"Pending","requiresSourceReconciliation":true,
             "isReviewed":{{reviewed.ToString().ToLowerInvariant()}}}
            """, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Equal(new DateTime(2026, 12, 13), row.InvoiceDate);
        Assert.Null(row.DueDate);
        Assert.Null(row.GrossAmount);
        Assert.Null(row.Currency);
        Assert.Equal(DocumentInvoiceKind.Unknown, row.Kind);
        Assert.Equal(DocumentInvoiceCandidateStatus.Pending, row.Status);
        Assert.Equal(DocumentApprovalStatus.Pending, row.SourceApprovalStatus);
        Assert.True(row.RequiresSourceReconciliation);
        Assert.Equal(reviewed, row.IsReviewed);
    }

    /// <summary>The source-review flag is displayed read-only without replacing the candidate status or stale warning.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Rows_DisplaySourceReviewAsReadOnlyBoolean(bool reviewed)
    {
        var row = new ReadDocumentInvoiceOverviewDto
        {
            Id = Guid.NewGuid(), DocumentId = Guid.NewGuid(), InvoiceNumber = "review-flag-row",
            IsReviewed = reviewed, Status = DocumentInvoiceCandidateStatus.Pending,
            RequiresSourceReconciliation = true
        };
        await using var context = await Context(Data([row]));
        var page = context.Render<Page>();
        page.WaitForAssertion(() => Assert.Contains("review-flag-row", page.Markup));

        Assert.Contains(T(context, "Documents.InvoiceOverview.IsReviewed"), page.Markup);
        Assert.Contains(T(context, "Documents.InvoiceOverview.Status.Pending"), page.Markup);
        Assert.Contains(T(context, "Documents.InvoiceOverview.StaleEvidence"), page.Markup);
        var checkbox = Assert.Single(page.FindComponents<MudCheckBox<bool?>>(), component => component.Instance.Disabled);
        Assert.Equal(reviewed, checkbox.Find("input").HasAttribute("checked"));
    }

    /// <summary>The Boolean grid filter and sort are passed to the backend without conflating them with candidate status.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Grid_ForwardsSourceReviewFilterAndSort(bool reviewed)
    {
        var data = Data([]);
        await using var context = await Context(data);
        var grid = context.Render<Page>().FindComponent<InvoiceGrid>();
        typeof(InvoiceGrid).GetField("_sortColumn", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(grid.Instance, "IsReviewed");
        var change = typeof(InvoiceGrid).GetMethod("OnBooleanColumnFilterChanged", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await grid.InvokeAsync(() => (Task)change.Invoke(grid.Instance, ["IsReviewed", reviewed])!);
        data.Verify(p => p.FetchAsync<ReadDocumentInvoiceOverviewDto>("api/DocumentInvoiceCandidates/overview",
            It.Is<GridQuery>(q => q.SortColumn == "IsReviewed" && q.ColumnFilter["IsReviewed"] == reviewed.ToString().ToLowerInvariant())), Times.AtLeastOnce);
    }

    /// <summary>Real grid callbacks forward pagination, search, sort and scalar filters without changing their meaning.</summary>
    [Fact]
    public async Task Grid_ForwardsPagingSortingSearchAndFilters()
    {
        var data = Data([]);
        await using var context = await Context(data);
        var page = context.Render<Page>();
        var grid = page.FindComponent<InvoiceGrid>();
        var filter = typeof(InvoiceGrid).GetField("Filter", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
            .GetValue(grid.Instance)!;
        var columns = (Dictionary<string, string>)filter.GetType().GetProperty("Columns")!.GetValue(filter)!;
        columns["Kind"] = "[Enum.Equals]:Incoming";
        columns["Status"] = "[Enum.Equals]:Pending";
        columns["Currency"] = "[String.Equals]:EUR";
        columns["InvoiceDate"] = "[Date.GreaterThanOrEqual]:2026-01-01";
        typeof(InvoiceGrid).GetField("_sortColumn", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(grid.Instance, "DueDate");
        typeof(InvoiceGrid).GetField("_sortAscending", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(grid.Instance, false);
        typeof(InvoiceGrid).GetField("FilterText", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.SetValue(grid.Instance, "Supplier");
        var load = typeof(InvoiceGrid).GetMethod("LoadServerData", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await grid.InvokeAsync(() => (Task)load.Invoke(grid.Instance, [new GridState<ReadDocumentInvoiceOverviewDto> { Page = 2, PageSize = 25 }, CancellationToken.None])!);
        data.Verify(p => p.FetchAsync<ReadDocumentInvoiceOverviewDto>("api/DocumentInvoiceCandidates/overview",
            It.Is<GridQuery>(q => q.Page == 3 && q.PageSize == 25 && q.SortColumn == "DueDate" && !q.SortAscending
                && q.GlobalFilter == "Supplier" && q.ColumnFilter["Kind"] == "[Enum.Equals]:Incoming"
                && q.ColumnFilter["InvoiceDate"] == "[Date.GreaterThanOrEqual]:2026-01-01")), Times.Once);
    }

    /// <summary>API failures are not presented as evidence that no invoices exist.</summary>
    [Theory]
    [InlineData(403, "AuthorizationOrTenantRequired")]
    [InlineData(404, "EndpointUnavailable")]
    [InlineData(400, "InvalidFilter")]
    [InlineData(500, "LoadError")]
    public async Task ApiErrors_ShowFeatureSpecificFeedback(int status, string suffix)
    {
        await using var context = await Context(Data([]));
        var page = context.Render<Page>();
        await page.InvokeAsync(() => context.Services.GetRequiredService<IApiExceptionNotifier>().NotifyAsync(
            new ApiExceptionNotification("api/DocumentInvoiceCandidates/overview?page=1", HttpMethod.Get,
                new ApiErrorResponse("test", "test", status, "trace"), null!), CancellationToken.None));
        Assert.Contains(T(context, "Documents.InvoiceOverview." + suffix), page.Markup);
    }

    /// <summary>Original document content is loaded only after the user invokes its authenticated action.</summary>
    [Fact]
    public async Task DocumentAction_LoadsContentOnDemand()
    {
        var id = Guid.NewGuid();
        var data = Data([new ReadDocumentInvoiceOverviewDto { Id = Guid.NewGuid(), DocumentId = id, InvoiceNumber = "download-row" }]);
        var cqrs = new Mock<ICqrsDataProvider>();
        cqrs.Setup(p => p.SendAsync<DocumentMetadata>($"api/Documents/{id}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DocumentMetadata { Id = id, OriginalFileName = "invoice.pdf", ContentType = "application/pdf" });
        var downloads = new Mock<IFileDownloadDataProvider>();
        downloads.Setup(p => p.DownloadFileAsync("api/Documents/{id:guid}/content", id)).ReturnsAsync(new byte[] { 1, 2 });
        await using var context = await DocumentsRazorTests.CreateContext("admin", services =>
        {
            services.AddSingleton(data.Object);
            services.AddSingleton(cqrs.Object);
            services.AddSingleton(downloads.Object);
        });
        context.Services.GetRequiredService<TestAuthorizationBackend>().Permissions.Add("DocumentRead");
        context.JSInterop.SetupModule("./js/document-download.js");
        var page = context.Render<Page>();
        page.WaitForAssertion(() => Assert.Contains("download-row", page.Markup));
        downloads.Verify(p => p.DownloadFileAsync(It.IsAny<string>(), It.IsAny<object>()), Times.Never);
        var button = page.FindComponents<MudButton>().Single(b => b.Markup.Contains(T(context, "Documents.InvoiceOverview.OpenDocument")));
        await page.InvokeAsync(() => button.Instance.OnClick.InvokeAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
        cqrs.Verify(p => p.SendAsync<DocumentMetadata>($"api/Documents/{id}", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()), Times.Once);
        downloads.Verify(p => p.DownloadFileAsync("api/Documents/{id:guid}/content", id), Times.Once);
    }

    /// <summary>Logging out removes already loaded tenant evidence from the rendered page.</summary>
    [Fact]
    public async Task Logout_RemovesLoadedEvidence()
    {
        await using var context = await Context(Data([new ReadDocumentInvoiceOverviewDto
        { Id = Guid.NewGuid(), DocumentId = Guid.NewGuid(), InvoiceNumber = "private-tenant-invoice" }]));
        var page = context.Render<Page>();
        page.WaitForAssertion(() => Assert.Contains("private-tenant-invoice", page.Markup));
        await page.InvokeAsync(() => context.Services.GetRequiredService<CurrentUserService>().LogoutAsync());
        page.WaitForAssertion(() => Assert.Empty(page.FindComponents<InvoiceGrid>()));
        Assert.DoesNotContain("private-tenant-invoice", page.Markup);
    }
    private static Mock<IGridDataProvider> Data(List<ReadDocumentInvoiceOverviewDto> rows)
    {
        var data = new Mock<IGridDataProvider>();
        data.Setup(p => p.FetchAsync<ReadDocumentInvoiceOverviewDto>(It.IsAny<string>(), It.IsAny<GridQuery>()))
            .ReturnsAsync(new GridResponse<ReadDocumentInvoiceOverviewDto> { Items = rows, Total = rows.Count, TotalPages = rows.Count > 0 ? 1 : 0 });
        return data;
    }

    private static async Task<BunitContext> Context(Mock<IGridDataProvider> data)
    {
        var context = await DocumentsRazorTests.CreateContext("admin", s => s.AddSingleton(data.Object));
        context.Services.GetRequiredService<TestAuthorizationBackend>().Permissions.Add("DocumentRead");
        return context;
    }

    private static string T(BunitContext context, string key) => context.Services.GetRequiredService<LanguageService>().T(key);
}
