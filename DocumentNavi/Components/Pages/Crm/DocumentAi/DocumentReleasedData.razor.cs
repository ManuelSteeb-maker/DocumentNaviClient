using Microsoft.AspNetCore.Components;
using Razor.Cqrs;
using Razor.Http;
using DocumentNavi.Models.Crm;

namespace DocumentNavi.Components.Pages.Crm.DocumentAi;

/// <summary>Core workspace destination for released accepted extraction data.</summary>
public partial class DocumentReleasedData
{
    private bool canAccessReleasedData;
    private bool loadingAcceptedExtraction;
    private Guid? acceptedDocumentId;
    private ReadDocumentExtractionDto? acceptedExtraction;
    private string? releasedDataErrorKey;
    private string? requestEndpoint;
    private ApiErrorResponse? requestError;

    private bool CanAccessReleasedData => canAccessReleasedData;
    private bool HasReleasedDataQueryCapability => false;

    [Inject]
    private ICqrsDataProvider CqrsDataProvider { get; set; } = default!;

    [Inject]
    private IApiExceptionNotifier ApiErrors { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnInitialized()
    {  
        ApiErrors.ExceptionCaptured += CaptureApiErrorAsync;
    }

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        canAccessReleasedData = CurrentUser.IsAuthenticated && await CurrentUser.IsInRole("admin");
        await base.OnInitializedAsync();

        if (!CanAccessReleasedData)
            return;

        await LoadAcceptedExtractionAsync();
    }

    private Task CaptureApiErrorAsync(ApiExceptionNotification notification)
    {
        if (notification.Endpoint.TrimStart('/') == requestEndpoint?.TrimStart('/'))
            requestError = notification.Error;
        return Task.CompletedTask;
    }

    private async Task LoadAcceptedExtractionAsync()
    {
        if (!acceptedDocumentId.HasValue)
        {
            acceptedExtraction = null;
            releasedDataErrorKey = null;
            return;
        }

        loadingAcceptedExtraction = true;
        releasedDataErrorKey = null;
        try
        {
            var endpoint = $"api/Documents/{acceptedDocumentId.Value}/extraction?target=Accepted";
            requestEndpoint = endpoint;
            requestError = null;
            acceptedExtraction = await CqrsDataProvider.SendAsync<ReadDocumentExtractionDto>(
                endpoint,
                HttpMethod.Get,
                cancellationToken: CancellationToken.None);

            if (requestError?.Status is (int)System.Net.HttpStatusCode.NotFound or (int)System.Net.HttpStatusCode.NoContent)
            {
                acceptedExtraction = null;
                releasedDataErrorKey = "Documents.Workspace.CapabilityUnavailable";
            }
        }
        catch
        {
            acceptedExtraction = null;
            releasedDataErrorKey = "Documents.Pipeline.LoadError";
        }
        finally
        {
            requestEndpoint = null;
            requestError = null;
            loadingAcceptedExtraction = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private Task OnAcceptedDocumentIdChanged(string? value)
    {
        acceptedDocumentId = Guid.TryParse(value, out var parsed) ? parsed : null;
        return LoadAcceptedExtractionAsync();
    }

    /// <summary>Detaches subscriptions.</summary>
    public void Dispose()
    {
        ApiErrors.ExceptionCaptured -= CaptureApiErrorAsync;
        GC.SuppressFinalize(this);
    }
}
