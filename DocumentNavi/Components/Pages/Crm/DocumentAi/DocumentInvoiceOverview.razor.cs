using System.Globalization;
using DocumentNavi.Models.Crm;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Razor.Components.GenericGrid;
using Razor.Cqrs;
using Razor.Crud;
using Razor.Http;

namespace DocumentNavi.Components.Pages.Crm.DocumentAi;

/// <summary>Read-only tenant-scoped invoice evidence overview; never a payment or balance statement.</summary>
public partial class DocumentInvoiceOverview
{
    private GenericGrid<ReadDocumentInvoiceOverviewDto>? grid;
    private bool canAccess;
    private bool disposed;
    private string? errorKey;

    [Inject] private IApiExceptionNotifier ApiErrors { get; set; } = default!;
    [Inject] private ICqrsDataProvider Cqrs { get; set; } = default!;
    [Inject] private IFileDownloadDataProvider FileDownloads { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        base.OnInitialized();
        ApiErrors.ExceptionCaptured += CaptureErrorAsync;
        CurrentUser.OnChange += UserChanged;
    }

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        await UpdateAccessAsync();
        await base.OnInitializedAsync();
    }

    private void UserChanged()
    {
        if (!disposed)
            _ = InvokeAsync(UpdateAccessAsync);
    }

    private async Task UpdateAccessAsync()
    {
        canAccess = false;
        errorKey = null;
        StateHasChanged();
        var version = CurrentUser.AuthorizationVersion;
        var allowed = CurrentUser.IsAuthenticated && await CurrentUser.IsInRole("admin")
            && await CurrentUser.HasPermission("DocumentRead");
        if (!disposed && version == CurrentUser.AuthorizationVersion)
        {
            canAccess = allowed;
            StateHasChanged();
        }
    }

    private Task CaptureErrorAsync(ApiExceptionNotification notification)
    {
        if (notification.Endpoint.Split('?')[0].TrimStart('/') != "api/DocumentInvoiceCandidates/overview")
            return Task.CompletedTask;
        return InvokeAsync(() =>
        {
            errorKey = notification.Error.Status switch
            {
                403 => "Documents.InvoiceOverview.AuthorizationOrTenantRequired",
                404 or 501 => "Documents.InvoiceOverview.EndpointUnavailable",
                400 => "Documents.InvoiceOverview.InvalidFilter",
                _ => "Documents.InvoiceOverview.LoadError"
            };
            StateHasChanged();
        });
    }

    private async Task RefreshAsync()
    {
        errorKey = null;
        if (canAccess && grid is not null)
            await grid.ReloadDataAsync();
    }

    private string Unknown(string? value) => string.IsNullOrWhiteSpace(value)
        ? LanguageService.T("Documents.InvoiceOverview.Unknown") : value;

    private string DateText(DateTime? value) => value?.ToString("d", CultureInfo.CurrentCulture)
        ?? LanguageService.T("Documents.InvoiceOverview.Unknown");

    private string AmountText(decimal? value) => value?.ToString("N2", CultureInfo.CurrentCulture)
        ?? LanguageService.T("Documents.InvoiceOverview.Unknown");

    private static RenderFragment<ReadDocumentInvoiceOverviewDto> TextCell(Func<ReadDocumentInvoiceOverviewDto, string> text)
        => row => builder => builder.AddContent(0, text(row));

    private IReadOnlyDictionary<string, RenderFragment<ReadDocumentInvoiceOverviewDto>> InvoiceCellTemplates =>
        new Dictionary<string, RenderFragment<ReadDocumentInvoiceOverviewDto>>
        {
            [nameof(ReadDocumentInvoiceOverviewDto.Kind)] = TextCell(row => LanguageService.T($"Documents.InvoiceOverview.Direction.{row.Kind}")),
            [nameof(ReadDocumentInvoiceOverviewDto.Status)] = TextCell(row => LanguageService.T($"Documents.InvoiceOverview.Status.{row.Status}")
                + (row.RequiresSourceReconciliation ? " — " + LanguageService.T("Documents.InvoiceOverview.StaleEvidence") : "")),
            [nameof(ReadDocumentInvoiceOverviewDto.IssuerName)] = TextCell(row => PartyText(row.IssuerName, row.Kind == DocumentInvoiceKind.Incoming)),
            [nameof(ReadDocumentInvoiceOverviewDto.RecipientName)] = TextCell(row => PartyText(row.RecipientName, row.Kind == DocumentInvoiceKind.Outgoing)),
            [nameof(ReadDocumentInvoiceOverviewDto.InvoiceNumber)] = TextCell(row => Unknown(row.InvoiceNumber)),
            [nameof(ReadDocumentInvoiceOverviewDto.InvoiceDate)] = TextCell(row => DateText(row.InvoiceDate)),
            [nameof(ReadDocumentInvoiceOverviewDto.DueDate)] = TextCell(row => DateText(row.DueDate)),
            [nameof(ReadDocumentInvoiceOverviewDto.NetAmount)] = TextCell(row => EvidenceAmount(row, row.NetAmount)),
            [nameof(ReadDocumentInvoiceOverviewDto.TaxAmount)] = TextCell(row => EvidenceAmount(row, row.TaxAmount)),
            [nameof(ReadDocumentInvoiceOverviewDto.GrossAmount)] = TextCell(row => EvidenceAmount(row, row.GrossAmount)),
            [nameof(ReadDocumentInvoiceOverviewDto.Currency)] = TextCell(row => Unknown(row.Currency)),
            [nameof(ReadDocumentInvoiceOverviewDto.RequiresSourceReconciliation)] = TextCell(row => LanguageService.T(row.RequiresSourceReconciliation
                ? "Documents.InvoiceOverview.StaleEvidence" : "Documents.InvoiceOverview.NoSourceConflictReported")),
            [nameof(ReadDocumentInvoiceOverviewDto.SourceApprovalStatus)] = TextCell(row => LanguageService.T($"Documents.InvoiceOverview.SourceApproval.{row.SourceApprovalStatus}")),
            [nameof(ReadDocumentInvoiceOverviewDto.DocumentId)] = row => builder =>
            {
                builder.OpenComponent<MudButton>(0);
                builder.AddAttribute(1, nameof(MudButton.OnClick), EventCallback.Factory.Create<Microsoft.AspNetCore.Components.Web.MouseEventArgs>(this, () => DownloadAsync(row.DocumentId)));
                builder.AddAttribute(2, nameof(MudButton.StartIcon), Icons.Material.Filled.Download);
                builder.AddAttribute(3, nameof(MudButton.ChildContent), (RenderFragment)(content => content.AddContent(0, LanguageService.T("Documents.InvoiceOverview.OpenDocument"))));
                builder.CloseComponent();
            }
        };

    private string PartyText(string? name, bool reportedCounterparty) => Unknown(name)
        + (reportedCounterparty ? " — " + LanguageService.T("Documents.InvoiceOverview.ReportedCounterparty") : "");

    private string EvidenceAmount(ReadDocumentInvoiceOverviewDto row, decimal? amount) => AmountText(amount)
        + (row.RequiresSourceReconciliation ? " — " + LanguageService.T("Documents.InvoiceOverview.StaleEvidence")
            : row.Status == DocumentInvoiceCandidateStatus.Pending ? " — " + LanguageService.T("Documents.InvoiceOverview.UnvalidatedAmount") : "");

    private async Task DownloadAsync(Guid documentId)
    {
        if (!canAccess || documentId == Guid.Empty)
            return;
        var version = CurrentUser.AuthorizationVersion;
        try
        {
            var document = await Cqrs.SendAsync<DocumentMetadata>($"api/Documents/{documentId}", HttpMethod.Get)
                ?? throw new InvalidOperationException();
            if (disposed || !canAccess || version != CurrentUser.AuthorizationVersion)
                return;
            var bytes = await FileDownloads.DownloadFileAsync("api/Documents/{id:guid}/content", documentId)
                ?? throw new InvalidOperationException();
            if (disposed || !canAccess || version != CurrentUser.AuthorizationVersion)
                return;
            using var stream = new MemoryStream(bytes);
            using var reference = new DotNetStreamReference(stream);
            await using var module = await JS.InvokeAsync<IJSObjectReference>("import", "./js/document-download.js");
            await module.InvokeVoidAsync("download", document.OriginalFileName, document.ContentType, reference);
        }
        catch (Exception)
        {
            errorKey = "Documents.Download.Error";
        }
    }

    /// <inheritdoc />
    protected override void OnDispose()
    {
        disposed = true;
        ApiErrors.ExceptionCaptured -= CaptureErrorAsync;
        CurrentUser.OnChange -= UserChanged;
        base.OnDispose();
    }
}
