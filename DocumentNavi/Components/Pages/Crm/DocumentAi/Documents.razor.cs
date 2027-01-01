using DocumentNavi.Services.Documents;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using MudBlazor;
using Razor.Components.GenericGrid;
using Razor.Components.Indicators;
using Razor.Components.JobUpdates;
using Razor.Cqrs;
using Razor.Crud;
using Razor.Grid;
using Razor.Http;
using Razor.Uploads;
using System.Text.Json;
using System.Net;
using System.Net.Http.Json;
using DocumentNavi.Models.Crm;
using DocumentNavi.Models.Crm.DocumentExtraction;

namespace DocumentNavi.Components.Pages.Crm.DocumentAi;

/// <summary>Admin upload orchestration; storage and extraction belong to the backend.</summary>
public partial class Documents
{
    private GenericGrid<DocumentMetadata>? documentGrid;
    private int detailVersion;
    private Guid? editDocumentId;
    private DocumentMetadata? editDocumentDetail;
    private bool disposed;
    private readonly Dictionary<Guid, DocumentMetadata> visibleDocuments = [];
    private CancellationTokenSource? notificationRefresh;
    private readonly CancellationTokenSource lifetime = new();
    private bool scanOnUpload = true;
    private bool isScanStarting;
    private bool isJobPanelVisible;
    private Guid scanJobId = Guid.NewGuid();
    private IReadOnlyList<DocumentMetadata> selectedDocuments = [];
    private IReadOnlyCollection<ExtractionTreeNode> selectedExtractionNodes = [];
    private readonly Dictionary<Guid, ReadDocumentBatchItemStatusDto> latestBatchItems = [];
    private readonly Dictionary<Guid, DateTime> latestBatchItemUpdatedAt = [];
    //private bool isBatchStatusUnavailable;
    private bool isBulkReviewing;
    private bool isReevaluating;
    private int _extractionTreeVersion;
    private Guid? bulkReviewJobId;
    private Guid? reevaluationJobId;
    private string? extractionSearchText;
    private DocumentDirection? extractionDirection;
    private DateTime? extractionFrom;
    private DateTime? extractionTo;
    private bool showPendingOnly = true;
    private IReadOnlyList<ExtractionTreeNode> extractionCategoryNodes = [];
    private bool canManageDocuments;
    private string? requestEndpoint;
    private ApiErrorResponse? requestError;
    private string? operationalSearchText;
    private bool? hasExportCapability;
    private bool loadingOperationalSettings;
    private string activeSavedViewKey = AllSavedViewKey;
    private Guid operationalViewSettingId;
    private const string FolderEndpoint = "api/DocumentFolders";
    private List<FolderDto> folders = [];
    private readonly HashSet<Guid> expandedFolders = [];
    private int assignmentVersion;
    private bool foldersAvailable;
    private bool folderBusy;
    private string? folderError;
    private bool folderEditing;
    private Guid? editingFolderId;
    private string folderName = "";
    private string folderParent = "";

    private static readonly JsonSerializerOptions SavedViewJsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Maximum number of extractions per bulk review request, mirrors the backend limit.</summary>
    private const int MaxBulkReviewCount = 20;

    /// <summary>Maximum number of category ids sent in one policy reevaluation request.</summary>
    private const int MaxReevaluationCategoryCount = IDocumentReevaluationClient.MaxReevaluationCategoryCount;

    private const string UnclassifiedCategoryKey = "unclassified";
    private const string DocumentsViewKey = "documents";
    private const string ExtractionsViewKey = "extractions";
    private const string OperationalSavedViewSettingName = "Documents.Overview.SavedView";
    private const string BatchStatusEndpointPrefix = "api/DocumentBatch";
    private const string AllSavedViewKey = "all";
    private const string LegacyMyReviewsSavedViewKey = "my-reviews";
    private const string UnknownMixedSavedViewKey = "unknown-mixed";
    private const string SourceConflictsSavedViewKey = "source-conflicts";
    private const string CustomSavedViewKey = "custom";

    /// <summary>Optional category identifier from the query string; limits the extraction tree to that category.</summary>
    [Parameter, SupplyParameterFromQuery(Name = "categoryKey")]
    public string? CategoryKey { get; set; }

    /// <summary>Optional workspace view from the query string.</summary>
    [Parameter, SupplyParameterFromQuery(Name = "view")]
    public string? View { get; set; }

    /// <summary>Client-side feedback limits.</summary>
    [Inject]
    private IOptions<DocumentUploadOptions> UploadOptions { get; set; } = default!;

    [Inject]
    private ICqrsDataProvider CqrsDataProvider { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;
    [Inject]
    private IFileDownloadDataProvider FileDownloads { get; set; } = default!;
    [Inject]
    private IJSRuntime JS { get; set; } = default!;
    [Inject]
    private IDialogService Dialogs { get; set; } = default!;
    [Inject]
    private DocumentReviewQueueState ReviewQueue { get; set; } = default!;
    [Inject]
    private IApiExceptionNotifier ApiErrors { get; set; } = default!;

    [Inject]
    private IDocumentReevaluationClient ReevaluationClient { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private UserAuthenticatedHttpClient FolderHttpClient { get; set; } = default!;

    private bool CanManageDocuments => canManageDocuments;
    private int activeWorkspaceTabIndex;
    private string CurrentDocumentsContextPath => BuildDocumentsContextPath(activeWorkspaceTabIndex == 1 ? ExtractionsViewKey : DocumentsViewKey);
    private string ReviewWorkspaceHref =>
        $"/crm/documents/review?facet=pending&returnUrl={Uri.EscapeDataString(CurrentDocumentsContextPath)}";
    private string DocumentApiEndpoint => BuildDocumentGridEndpoint();

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        
        hasExportCapability = false;
        ApiErrors.ExceptionCaptured += CaptureApiErrorAsync;
    }

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        canManageDocuments = CurrentUser.IsAuthenticated && await CurrentUser.IsInRole("admin");
        await base.OnInitializedAsync();

        if (!CanManageDocuments)
            return;

        await LoadOperationalViewAsync();
        await ReloadFoldersAsync();
    }

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        activeWorkspaceTabIndex = string.Equals(View, ExtractionsViewKey, StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        return Task.CompletedTask;
    }

    /// <summary>
    /// Performs post-render initialization by loading extraction categories on the first render when document
    /// management is available.
    /// </summary>
    /// <param name="firstRender">true when the component is being rendered for the first time; otherwise, false.</param>
    /// <returns>A task that represents the asynchronous post-render operation.</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && CanManageDocuments)
            await ReloadExtractionCategoriesAsync();
    }

    private Task OnWorkspaceTabChangedAsync(int index)
    {
        if (activeWorkspaceTabIndex == index)
            return Task.CompletedTask;

        activeWorkspaceTabIndex = index;
        var view = index == 1 ? ExtractionsViewKey : DocumentsViewKey;
        Navigation.NavigateTo(BuildDocumentsContextPath(view));
        return Task.CompletedTask;
    }

    private string BuildDocumentsContextPath(string view)
    {
        var query = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        if (string.Equals(view, ExtractionsViewKey, StringComparison.OrdinalIgnoreCase))
            query["view"] = ExtractionsViewKey;

        if (!string.IsNullOrWhiteSpace(CategoryKey))
            query["categoryKey"] = CategoryKey;

        return query.Count == 0 ? "/crm/documents" : QueryHelpers.AddQueryString("/crm/documents", query);
    }

    private string BuildDocumentGridEndpoint()
    {
        var query = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(operationalSearchText))
            query["globalFilter"] = operationalSearchText;

        return query.Count == 0 ? "api/Documents" : QueryHelpers.AddQueryString("api/Documents", query);
    }

    private async Task LoadOperationalViewAsync()
    {
        loadingOperationalSettings = true;
        try
        {
            var setting = await CqrsDataProvider.SendAsync<DocumentReviewUserSetting>(
                "/api/UserSettingCqrs/GetByAppUserIdAndSettingName",
                HttpMethod.Get,
                queryParameters: new Dictionary<string, string?>
                {
                    ["SettingName"] = OperationalSavedViewSettingName
                },
                cancellationToken: lifetime.Token);

            if (setting is null || string.IsNullOrWhiteSpace(setting.SettingValue))
            {
                activeSavedViewKey = AllSavedViewKey;
                return;
            }

            operationalViewSettingId = setting.Id;
            var saved = JsonSerializer.Deserialize<DocumentsOperationalSavedView>(setting.SettingValue, SavedViewJsonOptions);
            if (saved is null || saved.Key == LegacyMyReviewsSavedViewKey)
            {
                activeSavedViewKey = AllSavedViewKey;
                return;
            }

            ApplyOperationalSavedView(saved, false);
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
        {
        }
        catch
        {
            activeSavedViewKey = AllSavedViewKey;
        }
        finally
        {
            loadingOperationalSettings = false;
        }
    }

    private async Task ApplySavedViewAsync(string key)
    {
        activeSavedViewKey = key;

        var view = key switch
        {
            UnknownMixedSavedViewKey => DocumentsOperationalSavedView.UnknownMixed(),
            SourceConflictsSavedViewKey => DocumentsOperationalSavedView.SourceConflicts(),
            CustomSavedViewKey => new DocumentsOperationalSavedView
            {
                Key = CustomSavedViewKey,
                SearchText = operationalSearchText
            },
            _ => DocumentsOperationalSavedView.All()
        };

        ApplyOperationalSavedView(view, true);
        await SaveOperationalViewAsync();
    }

    private void ApplyOperationalSavedView(DocumentsOperationalSavedView view, bool updateKey)
    {
        if (updateKey)
            activeSavedViewKey = view.Key;

        operationalSearchText = view.SearchText;
        _ = RefreshDocumentsGridAsync();
    }

    private async Task SaveOperationalViewAsync()
    {
        if (!CanManageDocuments || loadingOperationalSettings)
            return;

        var payload = new DocumentsOperationalSavedView
        {
            Key = activeSavedViewKey,
            SearchText = operationalSearchText
        };

        var setting = new DocumentReviewUserSetting
        {
            Id = operationalViewSettingId,
            AppUserId = CurrentUser.GetAppUserIdOrEmpty(),
            SettingName = OperationalSavedViewSettingName,
            SettingValue = JsonSerializer.Serialize(payload, SavedViewJsonOptions)
        };

        try
        {
            if (operationalViewSettingId == Guid.Empty)
            {
                var created = await CqrsDataProvider.SendAsync<DocumentReviewUserSetting>("/api/UserSetting", HttpMethod.Post, setting, cancellationToken: lifetime.Token);
                operationalViewSettingId = created?.Id ?? Guid.Empty;
            }
            else
            {
                await CqrsDataProvider.SendAsync<object>($"/api/UserSetting/{operationalViewSettingId}", HttpMethod.Put, setting, cancellationToken: lifetime.Token);
            }

            Snackbar.Add(LanguageService.T("Documents.SavedView.Saved"), Severity.Success);
        }
        catch
        {
            Snackbar.Add(LanguageService.T("Documents.Review.SettingsUnavailable"), Severity.Warning);
        }
    }

    private async Task RefreshDocumentsGridAsync()
    {
        if (documentGrid is not null)
            await documentGrid.RefreshAsync();

        await InvokeAsync(StateHasChanged);
    }

    private sealed record DocumentOverviewSummary(string TotalCountText, string PendingReviewText, string FailedCountText);

    private sealed class DocumentsOperationalSavedView
    {
        public string Key { get; set; } = AllSavedViewKey;
        public string? SearchText { get; set; }

        public static DocumentsOperationalSavedView All() => new() { Key = AllSavedViewKey };

        public static DocumentsOperationalSavedView UnknownMixed() => new()
        {
            Key = UnknownMixedSavedViewKey,
            SearchText = "unknown mixed"
        };

        public static DocumentsOperationalSavedView SourceConflicts() => new()
        {
            Key = SourceConflictsSavedViewKey,
            SearchText = "conflict source"
        };
    }

    private DocumentUploadRequest CreateUploadRequest() => new()
    {
        Endpoint = "api/Documents/upload/bulk",
        JobId = scanJobId,
        FileFieldName = "file",
        BulkFileFieldName = "files",
        MaxFileCount = UploadOptions.Value.MaxFileCount,
        MaxFileSizeBytes = UploadOptions.Value.MaxFileSizeBytes,
        AllowedExtensions = UploadOptions.Value.EffectiveExtensions
    };

    private static Dictionary<string, string?> BuildFormFields(IBrowserFile file) => new()
    {
        ["title"] = file.Name[..Math.Min(file.Name.Length, 200)]
    };

    private async Task HandleUploadCompletedAsync()
    {
        if (documentGrid is not null)
            await documentGrid.RefreshAsync();
    }

    private Task HandleBulkUploadedAsync(DocumentBulkUploadResponse<DocumentMetadata> response)
    {
        if (response.ScanJobId is Guid acceptedId)
        {
            SetScanJob(acceptedId);
            isJobPanelVisible = true;
        }
        else
        {
            SetScanJob(Guid.NewGuid());
            isJobPanelVisible = false;
        }

        return Task.CompletedTask;
    }

    private async Task RescanSelectedAsync()
    {
        if (selectedDocuments.Count == 0 || isScanStarting)
        {
            return;
        }

        isScanStarting = true;
        var requestedId = Guid.NewGuid();
        try
        {
            SetScanJob(requestedId);
            isJobPanelVisible = true;
            await InvokeAsync(StateHasChanged);
            await Task.Yield();
            var response = await ScanDocumentsAsync(requestedId, [.. selectedDocuments.Select(d => d.Id)]);
            if (disposed || scanJobId != requestedId)
                return;
            if (response?.ScanJobId is { } acceptedId)
                SetScanJob(acceptedId);
            detailVersion++;
        }
        catch (Exception)
        {
            if (!disposed && scanJobId == requestedId)
            {
                isJobPanelVisible = false;
                Snackbar.Add(LanguageService.T("Documents.Pipeline.ScanError"), Severity.Error);
            }
        }
        finally
        {
            isScanStarting = false;
        }
    }

    private async Task<ScanDocumentsResponse?> ScanDocumentsAsync(Guid jobId, IReadOnlyList<Guid> documentIds) =>
        await CqrsDataProvider.SendAsync<ScanDocumentsResponse>(
            "api/Documents/scan",
            HttpMethod.Post,
            body: new { JobId = jobId, DocumentIds = documentIds }, cancellationToken: lifetime.Token);

    private async Task HandleScanStateChangedAsync(JobUpdateState state)
    {
        var expectedJobId = scanJobId;
        if (disposed || state.JobKey != expectedJobId.ToString() || state.LastUpdatedUtc is null)
            return;

        if (state.IsFailed)
            state.SetFailed(LanguageService.T("Documents.Pipeline.ScanError"));
        else if (state.IsCompleted)
            state.SetCompleted(LanguageService.T("Documents.Pipeline.Completed"));
        else
            state.SetProgress(state.ProgressPercent, "Documents.Pipeline.Processing");

        notificationRefresh?.Cancel();
        notificationRefresh?.Dispose();
        var request = notificationRefresh = new CancellationTokenSource();

        await LoadBatchSnapshotAsync(expectedJobId, state.LastUpdatedUtc.Value, request.Token);

        detailVersion++;
        foreach (var document in visibleDocuments.Values.ToArray())
        {
            try
            {
                var (updated, notFound) = await SendDocumentMetadataAsync(document.Id, request.Token);
                if (notFound)
                {
                    visibleDocuments.Remove(document.Id);
                    latestBatchItems.Remove(document.Id);
                    latestBatchItemUpdatedAt.Remove(document.Id);
                    continue;
                }

                if (disposed || request.IsCancellationRequested || scanJobId != expectedJobId)
                    return;

                if (updated is not null)
                {
                    document.ProcessingStatus = updated.ProcessingStatus;
                    document.LastFailedStep = updated.LastFailedStep;
                    document.PipelineState = updated.PipelineState;
                    document.ClassificationCategoryName = updated.ClassificationCategoryName;
                    document.ClassificationConfidence = updated.ClassificationConfidence;
                }
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested)
            {
                return;
            }
            catch (Exception)
            {
                if (disposed || request.IsCancellationRequested || scanJobId != expectedJobId)
                    return;
                Snackbar.Add(LanguageService.T("Documents.Pipeline.LoadError"), Severity.Error);
                break;
            }
        }

        if (disposed || request.IsCancellationRequested || scanJobId != expectedJobId ||
            !ReferenceEquals(request, notificationRefresh))
            return;

        if (state.IsCompleted || state.IsFailed)
        {
            if (documentGrid is not null)
                await documentGrid.RefreshAsync();

            if (state.IsFailed)
                Snackbar.Add(LanguageService.T("Documents.Pipeline.ScanError"), Severity.Error);

            isJobPanelVisible = false;
            SetScanJob(Guid.NewGuid());
        }
    }

    private async Task LoadBatchSnapshotAsync(Guid jobId, DateTimeOffset eventTimestamp, CancellationToken cancellationToken)
    {
        if (jobId == Guid.Empty)
            return;

        try
        {
            var snapshot = await CqrsDataProvider.SendAsync<ReadDocumentBatchStatusDto>(
                $"{BatchStatusEndpointPrefix}/{jobId}/status",
                HttpMethod.Get,
                cancellationToken: cancellationToken);

            if (snapshot is null)
                return;

            foreach (var item in snapshot.Items)
            {
                if (item.DocumentId == Guid.Empty)
                    continue;

                var updatedAtUtc = item.LastUpdatedAt.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(item.LastUpdatedAt, DateTimeKind.Utc)
                    : item.LastUpdatedAt.ToUniversalTime();

                if (updatedAtUtc > eventTimestamp.ToUniversalTime())
                    continue;

                if (latestBatchItemUpdatedAt.TryGetValue(item.DocumentId, out var current) && updatedAtUtc < current)
                    continue;

                latestBatchItemUpdatedAt[item.DocumentId] = updatedAtUtc;
                latestBatchItems[item.DocumentId] = item;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private Task CaptureApiErrorAsync(ApiExceptionNotification notification)
    {
        if (notification.Endpoint.TrimStart('/') == requestEndpoint?.TrimStart('/'))
            requestError = notification.Error;
        return Task.CompletedTask;
    }

    private sealed class FolderDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = "";
        public Guid? ParentId { get; set; }
        public Guid TenantId { get; set; }
        public string Path { get; set; } = "";
    }

    private IEnumerable<FolderDto> ValidParents => folders
        .Where(f => !editingFolderId.HasValue || !IsDescendantOrSelf(f.Id, editingFolderId.Value))
        .OrderBy(f => f.Path, StringComparer.CurrentCultureIgnoreCase);

    private List<FolderDto> UnreachableFolders => folders.Where(folder =>
    {
        var visited = new HashSet<Guid>();
        FolderDto? current = folder;
        while (current is not null && visited.Add(current.Id))
        {
            if (current.ParentId is null) return false;
            current = folders.FirstOrDefault(f => f.Id == current.ParentId);
        }
        return true;
    }).ToList();

    private bool IsDescendantOrSelf(Guid candidate, Guid ancestor)
    {
        var visited = new HashSet<Guid>();
        Guid? current = candidate;
        while (current is { } id && visited.Add(id))
        {
            if (id == ancestor) return true;
            current = folders.FirstOrDefault(f => f.Id == id)?.ParentId;
        }
        return false;
    }

    private void ToggleFolder(Guid id)
    {
        if (!expandedFolders.Add(id))
            expandedFolders.Remove(id);
    }

    private void StartCreateRoot()
    {
        editingFolderId = null;
        folderName = "";
        folderParent = "";
        folderEditing = true;
        folderError = null;
    }

    private void StartCreateChild(FolderDto parent)
    {
        StartCreateRoot();
        folderParent = parent.Id.ToString();
        expandedFolders.Add(parent.Id);
    }

    private void StartEditFolder(FolderDto folder)
    {
        editingFolderId = folder.Id;
        folderName = folder.Name;
        folderParent = folder.ParentId is { } parent && folders.Any(f => f.Id == parent) ? parent.ToString() : "";
        folderEditing = true;
        folderError = null;
    }

    private void CancelFolderEdit() => folderEditing = false;

    private void OnFolderMenuOpenChanged(bool open)
    {
        if (!open && !folderBusy)
            CancelFolderEdit();
    }

    private async Task OnFolderNameKeyDownAsync(Microsoft.AspNetCore.Components.Web.KeyboardEventArgs args)
    {
        if (folderBusy || !folderEditing) return;
        if (args.Key == "Enter")
            await SaveFolderAsync();
        else if (args.Key == "Escape")
            CancelFolderEdit();
    }

    private string FolderPath(DocumentMetadata document) => document.FolderId is not { } id
        ? LanguageService.T("Documents.Folders.Unassigned")
        : !foldersAvailable
            ? LanguageService.T("Documents.Folders.Unavailable")
            : folders.FirstOrDefault(f => f.Id == id)?.Path ?? $"{LanguageService.T("Documents.Folders.Unknown")} ({id})";

    private async Task ReloadFoldersAsync()
    {
        if (folderBusy) return;
        folderBusy = true;
        try { await LoadFoldersCoreAsync(); }
        finally { folderBusy = false; }
    }

    private async Task LoadFoldersCoreAsync()
    {
        folderError = null;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, FolderEndpoint);
            using var response = await FolderHttpClient.SendAsync(request, lifetime.Token);
            if (!response.IsSuccessStatusCode)
            {
                foldersAvailable = false;
                folderError = "Documents.Folders.LoadError";
                return;
            }
            var result = await response.Content.ReadFromJsonAsync<List<FolderDto>>(cancellationToken: lifetime.Token);
            if (result is null || result.Any(f => f is null || f.Id == Guid.Empty || f.Name is null || f.Path is null) || result.Select(f => f.Id).Distinct().Count() != result.Count)
                throw new JsonException();
            folders = result;
            foldersAvailable = true;
            expandedFolders.IntersectWith(folders.Select(f => f.Id));
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or UnauthorizedAccessException or InvalidOperationException or TaskCanceledException)
        {
            foldersAvailable = false;
            folderError = "Documents.Folders.LoadError";
        }
    }

    private async Task SaveFolderAsync()
    {
        if (folderBusy || !foldersAvailable) return;
        var name = folderName.Trim();
        if (name.Length is < 1 or > 200)
        {
            folderError = "Documents.Folders.InvalidName";
            return;
        }
        Guid? parent = null;
        if (folderParent.Length > 0)
        {
            if (!Guid.TryParse(folderParent, out var parentId) || !folders.Any(f => f.Id == parentId))
            {
                folderError = "Documents.Folders.InvalidParent";
                return;
            }
            if (editingFolderId is { } id && IsDescendantOrSelf(parentId, id))
            {
                folderError = "Documents.Folders.InvalidMove";
                return;
            }
            parent = parentId;
        }
        var endpoint = editingFolderId is { } folderId ? $"{FolderEndpoint}/{folderId}" : FolderEndpoint;
        var method = editingFolderId.HasValue ? HttpMethod.Put : HttpMethod.Post;
        folderBusy = true;
        folderError = null;
        try
        {
            if (await SendFolderWriteAsync(method, endpoint, new { name, parentId = parent }))
            {
                folderEditing = false;
                if (parent is { } parentId) expandedFolders.Add(parentId);
                await LoadFoldersCoreAsync();
                if (folderScope.Length > 0 && documentGrid is not null)
                    await documentGrid.ResetPagingAndReloadAsync();
            }
        }
        finally { folderBusy = false; }
    }

    private async Task DeleteFolderAsync(FolderDto folder)
    {
        if (folderBusy || !foldersAvailable) return;
        folderBusy = true;
        folderError = null;
        try
        {
            if (folders.Any(f => f.ParentId == folder.Id))
            {
                folderError = "Documents.Folders.NotEmpty";
                return;
            }
            if (await Dialogs.ShowMessageBoxAsync(LanguageService.T("Documents.Folders.Delete"),
                $"{LanguageService.T("Documents.Folders.DeleteConfirm")} {folder.Name}", yesText: LanguageService.T("Documents.Folders.Delete"),
                cancelText: LanguageService.T("Common.Cancel")) != true) return;
            if (await SendFolderWriteAsync(HttpMethod.Delete, $"{FolderEndpoint}/{folder.Id}", null))
            {
                if (editingFolderId == folder.Id) folderEditing = false;
                await LoadFoldersCoreAsync();
                if (folderScope == folder.Id.ToString())
                    await SelectFolderScopeAsync(string.Empty);
            }
        }
        finally { folderBusy = false; }
    }

    private async Task AssignFolderAsync(DocumentMetadata document, string? selectedValue)
    {
        if (folderBusy || !foldersAvailable) return;
        var value = selectedValue ?? "";
        Guid? folderId = null;
        if (value.Length > 0)
        {
            if (!Guid.TryParse(value, out var id) || !folders.Any(f => f.Id == id))
            {
                folderError = "Documents.Folders.InvalidParent";
                assignmentVersion++;
                return;
            }
            folderId = id;
        }
        folderBusy = true;
        folderError = null;
        try
        {
            if (await SendFolderWriteAsync(HttpMethod.Put, $"api/Documents/{document.Id}/folder", new { folderId }))
            {
                document.FolderId = folderId;
                if (documentGrid is not null) await documentGrid.ResetPagingAndReloadAsync();
            }
        }
        finally { folderBusy = false; assignmentVersion++; }
    }

    private async Task<bool> SendFolderWriteAsync(HttpMethod method, string endpoint, object? body)
    {
        try
        {
            using var request = new HttpRequestMessage(method, endpoint);
            if (body is not null) request.Content = JsonContent.Create(body);
            using var response = await FolderHttpClient.SendAsync(request, lifetime.Token);
            if (response.IsSuccessStatusCode) return true;
            var errorBody = await response.Content.ReadAsStringAsync(lifetime.Token);
            folderError = response.StatusCode switch
            {
                HttpStatusCode.Conflict => "Documents.Folders.NotEmpty",
                HttpStatusCode.NotFound => "Documents.Folders.NotFound",
                HttpStatusCode.BadRequest when errorBody.Contains("InvalidName", StringComparison.OrdinalIgnoreCase) => "Documents.Folders.InvalidName",
                HttpStatusCode.BadRequest when errorBody.Contains("InvalidParent", StringComparison.OrdinalIgnoreCase) => "Documents.Folders.InvalidParent",
                HttpStatusCode.BadRequest when errorBody.Contains("InvalidMove", StringComparison.OrdinalIgnoreCase) => "Documents.Folders.InvalidMove",
                _ => "Documents.Folders.SaveError"
            };
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (Exception ex) when (ex is HttpRequestException or UnauthorizedAccessException or InvalidOperationException or TaskCanceledException)
        {
            folderError = "Documents.Folders.SaveError";
        }
        return false;
    }

    private async Task<(DocumentMetadata? Metadata, bool NotFound)> SendDocumentMetadataAsync(Guid documentId, CancellationToken token)
    {
        var endpoint = $"api/Documents/{documentId}";
        requestEndpoint = endpoint;
        requestError = null;
        try
        {
            var result = await CqrsDataProvider.SendAsync<DocumentMetadata>(endpoint, HttpMethod.Get, cancellationToken: token);
            if (requestError?.Status == (int)System.Net.HttpStatusCode.NotFound)
            {
                await Task.Delay(500, token);
                requestError = null;
                result = await CqrsDataProvider.SendAsync<DocumentMetadata>(endpoint, HttpMethod.Get, cancellationToken: token);
            }

            return (result, requestError?.Status == (int)System.Net.HttpStatusCode.NotFound);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception) when (requestError?.Status == (int)System.Net.HttpStatusCode.NotFound)
        {
            return (null, true);
        }
        finally
        {
            requestEndpoint = null;
            requestError = null;
        }
    }

    private void SetScanJob(Guid id)
    {
        if (scanJobId == id)
            return;
        notificationRefresh?.Cancel();
        notificationRefresh?.Dispose();
        notificationRefresh = null;
        scanJobId = id;
    }

    private string ProcessingText(DocumentMetadata document)
    {
        visibleDocuments[document.Id] = document;
        if (visibleDocuments.Count > 200)
            visibleDocuments.Remove(visibleDocuments.Keys.First());

        var baseText = LanguageService.T($"Documents.Processing.{document.ProcessingStatus}") +
            (document.ProcessingStatus == DocumentProcessingStatus.Failed && document.LastFailedStep is { } step
                ? $" · {LanguageService.T($"Documents.Pipeline.{step}")}" : string.Empty);

        if (!latestBatchItems.TryGetValue(document.Id, out var item))
            return baseText;

        var stateText = LanguageService.T($"Documents.Batch.State.{item.State}");
        var retryText = item.RetryCount > 0 || item.Attempt > 0
            ? $" · {LanguageService.T("Documents.Batch.Attempt")} {item.Attempt} · {LanguageService.T("Documents.Batch.RetryCount")} {item.RetryCount}"
            : string.Empty;

        var safeCodeText = string.IsNullOrWhiteSpace(item.ErrorCode)
            ? string.Empty
            : $" · {item.ErrorCode}";

        return $"{baseText} · {stateText}{retryText}{safeCodeText}";
    }

    private bool TryGetBatchItem(DocumentMetadata document, out ReadDocumentBatchItemStatusDto? item)
    {
        if (latestBatchItems.TryGetValue(document.Id, out var value))
        {
            item = value;
            return true;
        }

        item = null;
        return false;
    }

    private static StatusSeverity BatchOutcomeSeverity(ReadDocumentBatchItemStatusDto item)
    {
        if (item.IsRetryExhausted)
            return StatusSeverity.Error;

        return item.State.ToLowerInvariant() switch
        {
            "succeeded" => StatusSeverity.Success,
            "failed" => StatusSeverity.Error,
            "retryexhausted" => StatusSeverity.Error,
            "running" => StatusSeverity.Info,
            "pending" => StatusSeverity.Info,
            "skipped" => StatusSeverity.Warning,
            _ => StatusSeverity.Info,
        };
    }

    private string BatchOutcomeLabel(ReadDocumentBatchItemStatusDto item) =>
        LanguageService.T($"Documents.Batch.State.{item.State}");

    private Task RefreshRows() => disposed || editDocumentId is not null
        ? Task.CompletedTask
        : InvokeAsync(StateHasChanged);

    private void EditDocument(object item)
    {
        editDocumentDetail = null;
        if (item is DocumentMetadata document)
        {
            editDocumentId = document.Id;
            editDocumentDetail = document;
            visibleDocuments[document.Id] = document;
            return;
        }

        Guid? id = item switch
        {
            Guid guid => guid,
            _ when Guid.TryParse(item?.ToString(), out var parsedId) => parsedId,
            _ => null
        };

        if (id is not { } editId)
            return;

        editDocumentId = editId;
        if (!visibleDocuments.TryGetValue(editId, out editDocumentDetail))
        {
            editDocumentDetail = new DocumentMetadata { Id = editId };
            visibleDocuments[editId] = editDocumentDetail;
        }
    }

    private void CloseEdit()
    {
        editDocumentId = null;
        editDocumentDetail = null;
    }

    private async Task HandleEditSavedAsync(DocumentEditModel document)
    {
        CloseEdit();
        if (documentGrid is not null)
            await documentGrid.RefreshAsync();
    }

    private async Task DeleteDocumentAsync(DocumentMetadata document)
    {
        if (await Dialogs.ShowMessageBoxAsync(LanguageService.T("Documents.Delete"),
                LanguageService.T("Documents.Delete.Confirm"), yesText: LanguageService.T("Documents.Delete"),
                cancelText: LanguageService.T("Common.Cancel")) != true)
            return;
        try
        {
            await CqrsDataProvider.SendAsync<object>($"api/Documents/{document.Id}", HttpMethod.Delete);
            visibleDocuments.Remove(document.Id);
            if (documentGrid is not null)
                await documentGrid.RefreshAsync();
        }
        catch (Exception)
        {
            Snackbar.Add(LanguageService.T("Documents.Delete.Error"), Severity.Error);
        }
    }

    private async Task DownloadDocumentAsync(DocumentMetadata document)
    {
        try
        {
            var bytes = await FileDownloads.DownloadFileAsync("api/Documents/{id:guid}/content", document.Id) ?? throw new InvalidOperationException();
            if (disposed)
                return;
            using var stream = new MemoryStream(bytes);
            using var reference = new DotNetStreamReference(stream);
            await using var module = await JS.InvokeAsync<IJSObjectReference>("import", "./js/document-download.js");
            await module.InvokeVoidAsync("download", document.OriginalFileName, document.ContentType, reference);
        }
        catch (Exception)
        {
            Snackbar.Add(LanguageService.T("Documents.Download.Error"), Severity.Error);
        }
    }

    private async Task HandleBulkReviewCompletedAsync(JobUpdateState state)
    {
        _extractionTreeVersion++;
        await ReviewQueue.RefreshAsync(lifetime.Token);
        await ReloadExtractionCategoriesAsync();
    }

    private async Task HandleReevaluationCompletedAsync(JobUpdateState state)
    {
        reevaluationJobId = null;
        _extractionTreeVersion++;
        await ReviewQueue.RefreshAsync(lifetime.Token);
        await ReloadExtractionCategoriesAsync();
    }

    private async Task ReloadExtractionCategoriesAsync()
    {
        extractionCategoryNodes = await LoadExtractionCategoriesAsync(lifetime.Token);
        _extractionTreeVersion++;
        await InvokeAsync(StateHasChanged);
    }

    private async Task<IReadOnlyList<ExtractionTreeNode>> LoadExtractionCategoriesAsync(CancellationToken cancellationToken)
    {
        var page = await CqrsDataProvider.SendAsync<GridResponse<ReadDocumentCategoryGroupDto>>(
            "api/Documents/extraction/groups",
            HttpMethod.Get,
            queryParameters: BuildExtractionGroupQuery(),
            cancellationToken: cancellationToken);
        return [.. (page?.Items ?? [])
            .Where(g => CategoryKey is null || g.CategoryId?.ToString() == CategoryKey)
            .OrderBy(g => g.CategoryId is null)
            .Select(g => ExtractionTreeNode.ForCategory(g))];
    }

    private async Task<IReadOnlyList<ExtractionTreeNode>> LoadExtractionDocumentsAsync(ExtractionTreeNode category, CancellationToken cancellationToken)
    {
        var categoryKey = category.Category?.CategoryId?.ToString() ?? UnclassifiedCategoryKey;
        var page = await CqrsDataProvider.SendAsync<GridResponse<ReadDocumentExtractionListDto>>(
            $"api/Documents/extraction/groups/{categoryKey}/items",
            HttpMethod.Get,
            queryParameters: BuildExtractionGroupQuery(),
            cancellationToken: cancellationToken);
        return [.. (page?.Items ?? []).Select(d => ExtractionTreeNode.ForDocument(d, category.Key))];
    }

    private async Task<IReadOnlyList<ExtractionTreeNode>> LoadExtractionFieldsAsync(ExtractionTreeNode document, CancellationToken cancellationToken)
    {
        var fields = await CqrsDataProvider.SendAsync<IReadOnlyList<ReadDocumentExtractedFieldDto>>(
            $"api/Documents/{document.Document!.DocumentId}/extraction/fields",
            HttpMethod.Get,
            cancellationToken: cancellationToken);
        return [.. (fields ?? []).Select(f => ExtractionTreeNode.ForField(f, document.Key))];
    }

    private Dictionary<string, string?> BuildExtractionGroupQuery()
    {
        var query = new Dictionary<string, string?>
        {
            ["pendingOnly"] = showPendingOnly.ToString().ToLowerInvariant(),
        };
        if (!string.IsNullOrWhiteSpace(extractionSearchText))
            query["globalFilter"] = extractionSearchText;
        if (extractionDirection is { } direction)
            query["direction"] = direction.ToString();
        if (extractionFrom is { } from)
            query["from"] = from.ToString("O");
        if (extractionTo is { } to)
            query["to"] = to.ToString("O");
        return query;
    }

    private void OnExtractionSelectionChanged(IReadOnlyCollection<ExtractionTreeNode> nodes)
    {
        selectedExtractionNodes = nodes;
    }

    private void OnExtractionSearchChanged(string? value)
    {
        extractionSearchText = value;
        _ = ReloadExtractionCategoriesAsync();
    }

    private void OnExtractionDirectionChanged(DocumentDirection? value)
    {
        extractionDirection = value;
        _ = ReloadExtractionCategoriesAsync();
    }

    private void OnExtractionFromChanged(DateTime? value)
    {
        extractionFrom = value;
        _ = ReloadExtractionCategoriesAsync();
    }

    private void OnExtractionToChanged(DateTime? value)
    {
        extractionTo = value;
        _ = ReloadExtractionCategoriesAsync();
    }

    private void ClearExtractionSelection()
    {
        selectedExtractionNodes = [];
    }

    private IReadOnlyList<ExtractionTreeNode> SelectedAiCategoryNodes =>
        [.. selectedExtractionNodes.Where(n => n.Kind == ExtractionNodeKind.Category && n.Category is { CategoryId: not null, IsAiSuggested: true })];

    private async Task ReviewSelectedAiCategoriesAsync(DocumentApprovalStatus status)
    {
        var categories = SelectedAiCategoryNodes;
        if (categories.Count == 0)
        {
            return;
        }

        isBulkReviewing = true;
        try
        {
            if (status == DocumentApprovalStatus.Approved)
            {
                await CqrsDataProvider.SendAsync<object>(
                    "api/DocumentCategory/bulk-approve",
                    HttpMethod.Post,
                    body: new { Ids = categories.Select(n => n.Category!.CategoryId!.Value).ToList() });
            }
            else
            {
                foreach (var node in categories)
                {
                    await CqrsDataProvider.SendAsync<object>(
                        $"api/DocumentCategory/{node.Category!.CategoryId}",
                        HttpMethod.Put,
                        body: new UpdateDocumentCategoryDto { ApprovalStatus = DocumentApprovalStatus.Rejected });
                }
            }

            ClearExtractionSelection();
            _extractionTreeVersion++;
            await ReloadExtractionCategoriesAsync();
        }
        finally
        {
            isBulkReviewing = false;
        }
    }

    private Task BulkApproveAsync() => BulkReviewAsync(DocumentApprovalStatus.Approved);

    private Task BulkRejectAsync() => BulkReviewAsync(DocumentApprovalStatus.Rejected);

    private async Task ReevaluateSelectedCategoriesAsync()
    {
        if (selectedExtractionNodes.Count == 0 || isBulkReviewing || isReevaluating)
        {
            return;
        }

        var hasDocuments = selectedExtractionNodes.Any(n => n.Kind == ExtractionNodeKind.Document);
        if (hasDocuments)
        {
            Snackbar.Add(LanguageService.T("Documents.BulkReview.MixedSelection"), Severity.Warning);
            return;
        }

        var categoryIds = selectedExtractionNodes
            .Where(n => n.Kind == ExtractionNodeKind.Category)
            .Select(n => n.Category?.CategoryId)
            .Where(id => id is not null)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        if (categoryIds.Count == 0)
        {
            Snackbar.Add(LanguageService.T("Documents.Reevaluation.CategoryRequired"), Severity.Warning);
            return;
        }

        if (categoryIds.Count > MaxReevaluationCategoryCount)
        {
            Snackbar.Add(LanguageService.T("Documents.Reevaluation.TooManyCategories", new { max = MaxReevaluationCategoryCount }), Severity.Warning);
            return;
        }

        isReevaluating = true;
        try
        {
            var requestedJobId = Guid.NewGuid();
            var response = categoryIds.Count == 1
                ? await ReevaluationClient.ReevaluateExtractionsAsync(new ReevaluateDocumentExtractionsDto
                {
                    JobId = requestedJobId,
                    CategoryId = categoryIds[0],
                    Trigger = DocumentReevaluationTrigger.Manual
                }, lifetime.Token)
                : await ReevaluationClient.ReevaluateByPolicyAsync(new ReevaluatePolicyDocumentExtractionsDto
                {
                    JobId = requestedJobId,
                    CategoryIds = categoryIds
                }, lifetime.Token);
            reevaluationJobId = response?.JobId ?? requestedJobId;
            ClearExtractionSelection();
            Snackbar.Add(LanguageService.T("Documents.Reevaluation.Started"), Severity.Info);
        }
        catch (ArgumentOutOfRangeException)
        {
            Snackbar.Add(LanguageService.T("Documents.Reevaluation.ValidationError"), Severity.Warning);
        }
        catch (Exception)
        {
            Snackbar.Add(LanguageService.T("Documents.Reevaluation.Error"), Severity.Error);
        }
        finally
        {
            isReevaluating = false;
        }
    }

    private async Task BulkReviewAsync(DocumentApprovalStatus decision)
    {
        if (selectedExtractionNodes.Count == 0 || isBulkReviewing)
        {
            return;
        }

        var categories = selectedExtractionNodes
            .Where(n => n.Kind == ExtractionNodeKind.Category)
            .Select(n => n.Category!.CategoryId)
            .ToList();
        var documentIds = selectedExtractionNodes
            .Where(n => n.Kind == ExtractionNodeKind.Document)
            .Select(n => n.Document!.DocumentId)
            .Distinct()
            .ToList();

        if (categories.Count > 0 && documentIds.Count > 0)
        {
            Snackbar.Add(LanguageService.T("Documents.BulkReview.MixedSelection"), Severity.Warning);
            return;
        }

        isBulkReviewing = true;
        try
        {
            var jobId = Guid.NewGuid();
            bulkReviewJobId = jobId;
            StateHasChanged();
            object body = categories.Count > 0
                ? new { JobId = jobId, CategoryIds = categories, Decision = decision }
                : new { JobId = jobId, DocumentIds = documentIds, Decision = decision };
            await CqrsDataProvider.SendAsync<BulkReviewJobResponse>(
                "api/Documents/extraction/bulk-review",
                HttpMethod.Post,
                body: body);
            ClearExtractionSelection();
            Snackbar.Add(LanguageService.T("Documents.BulkReview.Started"), Severity.Info);
        }
        catch (Exception)
        {
            Snackbar.Add(LanguageService.T("Documents.BulkReview.Error"), Severity.Error);
        }
        finally
        {
            isBulkReviewing = false;
        }
    }

    private async Task<IReadOnlyList<ExtractionTreeNode>> LoadExtractionChildrenAsync(ExtractionTreeNode node, CancellationToken cancellationToken) =>
        node.Kind switch
        {
            ExtractionNodeKind.Category => await LoadExtractionDocumentsAsync(node, cancellationToken),
            ExtractionNodeKind.Document => await LoadExtractionFieldsAsync(node, cancellationToken),
            _ => [],
        };

    private static bool HasExtractionChildren(ExtractionTreeNode node) => node.Kind != ExtractionNodeKind.Field;

    private static bool IsExtractionSelectable(ExtractionTreeNode node) => node.Kind != ExtractionNodeKind.Field;

    private static string ExtractionKey(ExtractionTreeNode node) => node.Key;

    private void OnPendingOnlyChanged(bool value)
    {
        showPendingOnly = value;
        ClearExtractionSelection();
        _ = ReloadExtractionCategoriesAsync();
    }

    /// <summary>Detaches subscriptions</summary>
    public void Dispose()
    {
        disposed = true;
        ApiErrors.ExceptionCaptured -= CaptureApiErrorAsync;
        notificationRefresh?.Cancel();
        notificationRefresh?.Dispose();
        lifetime.Cancel();
        lifetime.Dispose();
        GC.SuppressFinalize(this);
    }
}
