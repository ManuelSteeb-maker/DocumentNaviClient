using Microsoft.AspNetCore.Components;
using MudBlazor;
using Razor.Components.Common;
using Razor.Components.GenericGrid;
using Razor.Components.JobUpdates;
using Razor.Components.Shared;
using Razor.Cqrs;
using System.Diagnostics;
using DocumentNavi.Models.Masterdata.AiPrompt;
using DocumentNavi.Models.Masterdata.Localization;

namespace DocumentNavi.Components.Pages.Masterdata.Translation;

/// <summary>
/// Blazor component for displaying and managing localization master data.
/// </summary>
public partial class MissingLocalizationAdmin : Base, IDisposable, IAsyncDisposable
{
    private readonly CancellationTokenSource lifetime = new();
    private bool disposed;
    private bool isApplyingSuggestions;
    private IReadOnlyList<ReadMissingTranslation> selectedItems = [];
    private IReadOnlyList<ReadTranslationSuggestionDto> selectedSuggestionItems = [];
    private Guid createSuggestionJobId = Guid.NewGuid();
    private bool isCreateSuggestionJobVisible;
    private Guid applySuggestionJobId = Guid.NewGuid();
    private bool isApplySuggestionJobVisible;
    private GenericGrid<ReadTranslationSuggestionDto>? translationSuggestionsGrid;
    private Guid[] pendingCreateSuggestionIds = [];
    private bool createSuggestionRequestPending;
    private bool isCreatingSuggestions;
    private ReadAiPromptWithCategoryDto[] aiPrompts = [];
    private string? selectedPromptKey;

    [Inject] private ICqrsDataProvider CqrsDataProvider { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;

    private bool CanApplySelectedSuggestions => selectedSuggestionItems.Count > 0 && !isApplyingSuggestions;
    private bool CanCreateSuggestions => selectedItems.Count > 0 && !isCreatingSuggestions && !string.IsNullOrWhiteSpace(selectedPromptKey);

    private string SelectedPromptTooltip => aiPrompts.FirstOrDefault(p => p.Key == selectedPromptKey)?.Prompt
        ?? LanguageService.T("MissingLocalization.PromptSelector.EmptyTooltip");

    private Task OnSelectedPromptKeyChanged(string value)
    {
        selectedPromptKey = value;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        LanguageService?.OnChange += RefreshPage;
    }

    private void RefreshPage() => _ = InvokeAsync(StateHasChanged);

    private async Task LoadPromptsAsync()
    {
        try
        {
            var page = await CqrsDataProvider.SendAsync<Razor.Grid.GridResponse<ReadAiPromptWithCategoryDto>>(
                "api/AiPromptCqrs/GetAiPrompts?page=1&pageSize=200&CategoryKey=translation",
                HttpMethod.Get,
                cancellationToken: lifetime.Token);

            aiPrompts = page?.Items
                .Where(prompt => !string.IsNullOrWhiteSpace(prompt.Key))
                .OrderBy(prompt => prompt.Key)
                .ToArray() ?? [];

            if (aiPrompts.Length > 0)
                selectedPromptKey ??= aiPrompts[0].Key;
        }
        catch (Exception)
        {
            aiPrompts = [];
            selectedPromptKey = null;
            Snackbar.Add(LanguageService.T("MissingLocalization.PromptSelector.LoadError"), Severity.Warning);
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            await LoadPromptsAsync();
            await InvokeAsync(StateHasChanged);
        }

        if (!createSuggestionRequestPending || isCreatingSuggestions)
            return;

        createSuggestionRequestPending = false;
        isCreatingSuggestions = true;

        try
        {
            await CqrsDataProvider.SendAsync<object>(
                "api/MissingTranslations/generate-translations",
                HttpMethod.Post,
                body: pendingCreateSuggestionIds,
                queryParameters: new Dictionary<string, string?>
                {
                    ["jobId"] = createSuggestionJobId.ToString(),
                    ["promptKey"] = selectedPromptKey
                },
                cancellationToken: lifetime.Token);
        }
        catch (Exception)
        {
            isCreateSuggestionJobVisible = false;
            Snackbar.Add(LanguageService.T("MissingLocalization.CreateError"), Severity.Error);
            await InvokeAsync(StateHasChanged);
        }
        finally
        {
            isCreatingSuggestions = false;
            pendingCreateSuggestionIds = [];
        }
    }

    private async Task CreateMissingTranslationAsync()
    {
        if (selectedItems.Count == 0 || isCreatingSuggestions)
            return;

        if (string.IsNullOrWhiteSpace(selectedPromptKey))
        {
            Snackbar.Add(LanguageService.T("MissingLocalization.PromptSelector.Required"), Severity.Warning);
            return;
        }

        createSuggestionJobId = Guid.NewGuid();
        pendingCreateSuggestionIds = [.. selectedItems.Select(item => item.Id)];
        isCreateSuggestionJobVisible = true;
        createSuggestionRequestPending = true;
        await InvokeAsync(StateHasChanged);
    }

    private async Task ApplySelectedSuggestionsAsync()
    {
        if (!CanApplySelectedSuggestions)
            return;

        isApplyingSuggestions = true;
        var jobId = Guid.NewGuid();
        applySuggestionJobId = jobId;
        isApplySuggestionJobVisible = true;
        TraceApplyFlow($"Apply start: jobId={jobId}, selected={selectedSuggestionItems.Count}, visible={isApplySuggestionJobVisible}");
        await InvokeAsync(StateHasChanged);
        TraceApplyFlow($"Apply render requested: jobId={jobId}, visible={isApplySuggestionJobVisible}");

        try
        {
            await CqrsDataProvider.SendAsync<object>(
                $"api/TranslationSuggestions/{jobId}/apply-suggestions",
                HttpMethod.Post,
                body: selectedSuggestionItems.Select(item => item.Id).ToArray(),
                cancellationToken: lifetime.Token);

            TraceApplyFlow($"Apply request accepted: jobId={jobId}");
            Snackbar.Add(LanguageService.T("MissingLocalization.ApplySuggestions.Accepted"), Severity.Info);
        }
        catch (Exception ex)
        {
            isApplySuggestionJobVisible = false;
            TraceApplyFlow($"Apply request failed: jobId={jobId}, error={ex.Message}");
            Snackbar.Add(LanguageService.T("MissingLocalization.ApplySuggestions.Error"), Severity.Error);
        }
        finally
        {
            isApplyingSuggestions = false;
            TraceApplyFlow($"Apply finished request phase: jobId={jobId}, visible={isApplySuggestionJobVisible}");
            await InvokeAsync(StateHasChanged);
        }
    }

    private Task HandleCreateSuggestionJobStateChangedAsync(JobUpdateState state)
    {
        if (state.JobKey != createSuggestionJobId.ToString())
            return Task.CompletedTask;

        if (state.IsCompleted || state.IsFailed)
            isCreateSuggestionJobVisible = false;

        return Task.CompletedTask;
    }

    private async Task HandleApplySuggestionJobCompletedAsync(JobUpdateState state)
    {
        var expectedJobKey = applySuggestionJobId.ToString();
        TraceApplyFlow($"Apply completed callback: expected={expectedJobKey}, incoming={state.JobKey}, progress={state.ProgressPercent}");

        if (state.JobKey != expectedJobKey)
            return;

        isApplySuggestionJobVisible = false;
        Snackbar.Add(LanguageService.T("MissingLocalization.ApplySuggestions.Completed"), Severity.Success);

        if (translationSuggestionsGrid is not null)
            await translationSuggestionsGrid.RefreshAsync();

        await InvokeAsync(StateHasChanged);
    }

    private async Task HandleApplySuggestionJobFailedAsync(JobUpdateState state)
    {
        var expectedJobKey = applySuggestionJobId.ToString();
        TraceApplyFlow($"Apply failed callback: expected={expectedJobKey}, incoming={state.JobKey}, progress={state.ProgressPercent}");

        if (state.JobKey != expectedJobKey)
            return;

        isApplySuggestionJobVisible = false;
        Snackbar.Add(LanguageService.T("MissingLocalization.ApplySuggestions.Error"), Severity.Error);
        await InvokeAsync(StateHasChanged);
    }

    private static Task SaveItemAsync() => Task.CompletedTask;

    private async Task OpenDialog(object item)
    {
        var itemDisplayText = item.ToString() ?? string.Empty;
        var parameters = new DialogParameters<ConfirmDialog>
        {
            { x => x.Item, itemDisplayText },
            { x => x.OnConfirm, new Func<Task>(() => ExecuteDeleteAsync("test", item)) },
            { x => x.OnCancel, new Func<Task>(HandleDeleteCancelledAsync) }
        };

        await DialogService.ShowAsync<ConfirmDialog>(LanguageService.T("Components.Shared.ConfirmDialog.Title"), parameters);
    }

    /// <summary>
    /// Handles cancellation of a delete operation.
    /// </summary>
    /// <remarks>Override to run custom logic when a delete action is canceled.</remarks>
    /// <returns>A task that represents the asynchronous cancellation-handling operation.</returns>
    protected virtual Task HandleDeleteCancelledAsync() => Task.CompletedTask;

    /// <summary>
    /// Executes an asynchronous delete operation for the specified identifier and item.
    /// </summary>
    /// <remarks>The default implementation returns a completed task.</remarks>
    /// <param name="id">Identifier of the item to delete.</param>
    /// <param name="item">Item associated with the delete operation.</param>
    /// <returns>A task that represents the asynchronous delete operation.</returns>
    protected virtual Task ExecuteDeleteAsync(object? id, object? item) => Task.CompletedTask;

    private static void TraceApplyFlow(string message)
    {
        Debug.WriteLine($"[MissingLocalizationAdmin] {message}");
    }

    /// <inheritdoc />
    public void Dispose()
    {
        DisposeAsync().AsTask().GetAwaiter().GetResult();
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        if (disposed)
            return ValueTask.CompletedTask;

        disposed = true;
        LanguageService?.OnChange -= RefreshPage;

        lifetime.Cancel();
        lifetime.Dispose();
        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }
}
