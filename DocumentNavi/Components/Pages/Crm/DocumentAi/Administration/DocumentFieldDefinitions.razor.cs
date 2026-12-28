using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using DocumentNavi.Models.Crm;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Razor.Components.GenericGrid;
using Razor.Http;

namespace DocumentNavi.Components.Pages.Crm.DocumentAi.Administration;

/// <summary>Administration of tenant-owned document field definitions.</summary>
public partial class DocumentFieldDefinitions : IHandleEvent
{
    private const string Endpoint = "api/DocumentFieldDefinition";
    private ReadDocumentFieldDefinitionDto? original;
    private bool isCreating;
    private bool? createModelScope;
    private bool isBusy;
    private int gridVersion;

    [Inject] private UserAuthenticatedHttpClient HttpClient { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private ILogger<DocumentFieldDefinitions> Logger { get; set; } = default!;

    private static IReadOnlyCollection<GridDropdownFilterDefinition> DropdownFilters { get; } =
    [
        new() { ColumnName = nameof(ReadDocumentFieldDefinitionDto.ModelId), ApiEndpoint = "api/PrebuiltDocumentModel", DisplayProperty = "ModelId", ValueProperty = "Id", FilterKey = "scopeModelId" },
        new() { ColumnName = nameof(ReadDocumentFieldDefinitionDto.CategoryKey), ApiEndpoint = "api/DocumentCategory/categoriesFilter", DisplayProperty = "Name", ValueProperty = "Key", FilterKey = "categoryKey" }
    ];

    // GenericEdit recreates its model on parameter changes; render only on deliberate page transitions.
    Task IHandleEvent.HandleEventAsync(EventCallbackWorkItem item, object? argument) => item.InvokeAsync(argument);

    private void Create()
    {
        isCreating = true;
        StateHasChanged();
    }

    private void SetCreateModelScope(bool value)
    {
        createModelScope = value;
        StateHasChanged();
    }

    private async Task EditAsync(object? id)
    {
        if (isBusy || id is not Guid definitionId || definitionId == Guid.Empty)
            return;

        isBusy = true;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{Endpoint}/{definitionId}");
            using var response = await HttpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();
            var loaded = await response.Content.ReadFromJsonAsync<ReadDocumentFieldDefinitionDto>();
            if (loaded is null || loaded.Id != definitionId || loaded.PrebuiltDocumentModelId.HasValue == loaded.CategoryId.HasValue)
                throw new InvalidOperationException("The field definition response has an invalid identity or scope.");
            original = loaded;
            StateHasChanged();
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or UnauthorizedAccessException or InvalidOperationException)
        {
            Logger.LogWarning(ex, "Could not load document field definition {DefinitionId}", definitionId);
            Snackbar.Add(LanguageService.T("DocumentFieldDefinition.LoadError"), Severity.Error);
        }
        finally
        {
            isBusy = false;
        }
    }

    private void InitializeEdit(DocumentFieldDefinitionEditModel model)
    {
        var source = original ?? throw new InvalidOperationException("No definition is being edited.");
        model.CategoryId = source.CategoryId;
        model.FieldKey = source.FieldKey;
        model.LabelKey = source.LabelKey;
        model.Group = source.Group;
        model.SortOrder = source.SortOrder;
        model.Icon = source.Icon;
        model.IsKeyField = source.IsKeyField;
        model.ValueKind = source.ValueKind;
        model.IsRequired = source.IsRequired;
        model.Comment = source.Comment;
    }

    private void InitializeModelEdit(ModelScopedDocumentFieldDefinitionEditModel model) => InitializeEdit(model);

    private Task CreateAsync(CreateDocumentFieldDefinitionEditModel model) => CreateWithScopeAsync(model, null, model.CategoryId);

    private Task CreateModelAsync(CreateModelScopedDocumentFieldDefinitionEditModel model) => CreateWithScopeAsync(model, model.PrebuiltDocumentModelId, null);

    private async Task CreateWithScopeAsync(CreateDocumentFieldDefinitionEditModel model, Guid? modelId, Guid? categoryId)
    {
        if (categoryId.HasValue == modelId.HasValue || categoryId == Guid.Empty || modelId == Guid.Empty)
            throw new InvalidOperationException(LanguageService.T("DocumentFieldDefinition.ScopeRequired"));
        var fieldKey = model.FieldKey;
        if (!Validate(model) || string.IsNullOrEmpty(fieldKey) || fieldKey.Length > 200 ||
            !Regex.IsMatch(fieldKey, @"^[A-Za-z_][A-Za-z0-9_]*(\[(\*|[0-9]+)\])?(\.[A-Za-z_][A-Za-z0-9_]*(\[(\*|[0-9]+)\])?)*$"))
            throw new InvalidOperationException(LanguageService.T("DocumentFieldDefinition.InvalidFields"));
        await PersistAsync(HttpMethod.Post, Endpoint, MakePayload(model, fieldKey, modelId, categoryId));
    }

    private Task SaveModelAsync(ModelScopedDocumentFieldDefinitionEditModel model) => SaveAsync(model);

    private async Task SaveAsync(DocumentFieldDefinitionEditModel model)
    {
        var source = original ?? throw new InvalidOperationException("No definition is being edited.");
        var categoryId = source.PrebuiltDocumentModelId.HasValue ? null : model.CategoryId;
        if (!Validate(model) || (!source.PrebuiltDocumentModelId.HasValue && (!categoryId.HasValue || categoryId == Guid.Empty)))
            throw new InvalidOperationException(LanguageService.T("DocumentFieldDefinition.InvalidFields"));
        await PersistAsync(HttpMethod.Put, $"{Endpoint}/{source.Id}", MakePayload(model, source.FieldKey, source.PrebuiltDocumentModelId, categoryId));
    }

    private static bool Validate(DocumentFieldDefinitionEditModel model) =>
        !string.IsNullOrWhiteSpace(model.LabelKey) && model.LabelKey.Length <= 200 &&
        (model.Icon is null || model.Icon.Length <= 100) && model.SortOrder >= 0 &&
        Enum.IsDefined(model.Group) && Enum.IsDefined(model.ValueKind);

    private static object MakePayload(DocumentFieldDefinitionEditModel model, string fieldKey, Guid? modelId, Guid? categoryId) => new
    {
        PrebuiltDocumentModelId = modelId,
        CategoryId = categoryId,
        FieldKey = fieldKey,
        model.LabelKey,
        model.Group,
        model.SortOrder,
        model.Icon,
        model.IsKeyField,
        model.ValueKind,
        model.IsRequired,
        model.Comment
    };

    private async Task PersistAsync(HttpMethod method, string endpoint, object payload)
    {
        if (isBusy)
            throw new InvalidOperationException(LanguageService.T("DocumentFieldDefinition.SaveInProgress"));
        isBusy = true;
        try
        {
            using var request = new HttpRequestMessage(method, endpoint) { Content = JsonContent.Create(payload) };
            using var response = await HttpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();
            CloseEditor();
        }
        catch (Exception ex) when (ex is HttpRequestException or UnauthorizedAccessException or InvalidOperationException)
        {
            Logger.LogWarning(ex, "Could not save document field definition at {Endpoint}", endpoint);
            throw new InvalidOperationException(LanguageService.T("DocumentFieldDefinition.SaveError"), ex);
        }
        finally
        {
            isBusy = false;
        }
    }

    private async Task DeleteAsync(ReadDocumentFieldDefinitionDto item)
    {
        if (isBusy) return;
        isBusy = true;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Delete, $"{Endpoint}/{item.Id}");
            using var response = await HttpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();
            gridVersion++;
            StateHasChanged();
        }
        catch (Exception ex) when (ex is HttpRequestException or UnauthorizedAccessException or InvalidOperationException)
        {
            Logger.LogWarning(ex, "Could not delete document field definition {DefinitionId}", item.Id);
            Snackbar.Add(LanguageService.T("DocumentFieldDefinition.DeleteError"), Severity.Error);
        }
        finally
        {
            isBusy = false;
        }
    }

    private void CancelEditor()
    {
        if (!isBusy)
            CloseEditor();
    }

    private void CloseEditor()
    {
        original = null;
        isCreating = false;
        createModelScope = null;
        gridVersion++;
        StateHasChanged();
    }
}
