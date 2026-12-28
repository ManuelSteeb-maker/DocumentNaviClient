using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Bunit;
using Bunit.TestDoubles;
using DocumentNavi.Models.Crm;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Moq;
using MudBlazor;
using Razor.Components.GenericEdit;
using Razor.Components.GenericGrid;
using Razor.Edit;
using Razor.Http;
using Razor.Services;
using FieldPage = global::DocumentNavi.Components.Pages.Crm.DocumentAi.Administration.DocumentFieldDefinitions;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;

/// <summary>Exercises field-definition administration and its complete write payloads.</summary>
public sealed class DocumentFieldDefinitionsTests
{
    /// <summary>The list uses the joined API and the model and category filter aliases.</summary>
    [Fact]
    public async Task Grid_UsesJoinedEndpointAndScopeFilters()
    {
        var handler = new RecordingHandler();
        await using var context = await CreateContext(handler);
        var page = context.Render<FieldPage>();
        var parameters = page.FindComponent<Stub<GenericGrid<ReadDocumentFieldDefinitionDto>>>().Instance.Parameters;

        Assert.Equal("api/DocumentFieldDefinition/definitionsFilter", parameters.Get(p => p.ApiEndpoint));
        Assert.True(parameters.Get(p => p.EnableActionHeaderClick));
        Assert.True(parameters.Get(p => p.EnableEditAction));
        Assert.True(parameters.Get(p => p.EnableDeleteAction));
        var filters = parameters.Get(p => p.DropdownFilters);
        Assert.Contains(filters, f => f.ColumnName == "ModelId" && f.FilterKey == "scopeModelId" && f.ValueProperty == "Id");
        Assert.Contains(filters, f => f.ColumnName == "CategoryKey" && f.FilterKey == "categoryKey" && f.ValueProperty == "Key");
    }

    /// <summary>Creating requires exactly one scope and leaves ownership to the backend.</summary>
    [Fact]
    public async Task Create_ValidatesScopeAndSendsBackendOwnedTenant()
    {
        var handler = new RecordingHandler();
        await using var context = await CreateContext(handler);
        var page = context.Render<FieldPage>();
        var grid = page.FindComponent<Stub<GenericGrid<ReadDocumentFieldDefinitionDto>>>();
        await page.InvokeAsync(() => grid.Instance.Parameters.Get(p => p.OnActionHeaderClick).InvokeAsync());
        page.Find("#definition-create-category").Click();
        var editor = page.FindComponent<Stub<GenericEdit<CreateDocumentFieldDefinitionEditModel>>>();
        var model = new CreateDocumentFieldDefinitionEditModel { FieldKey = "Items[*].Amount", LabelKey = "Fields.Amount" };
        await Assert.ThrowsAsync<InvalidOperationException>(() => page.InvokeAsync(() => editor.Instance.Parameters.Get(p => p.OnSaved).InvokeAsync(model)));
        Assert.Empty(handler.Requests);

        model.CategoryId = Guid.NewGuid();
        await page.InvokeAsync(() => editor.Instance.Parameters.Get(p => p.OnSaved).InvokeAsync(model));
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/api/DocumentFieldDefinition", request.Path);
        Assert.Equal(model.CategoryId.ToString(), request.Body!.Value.GetProperty("categoryId").GetString());
        Assert.Equal("Items[*].Amount", request.Body.Value.GetProperty("fieldKey").GetString());
        Assert.False(request.Body.Value.TryGetProperty("tenantId", out _));
    }

    /// <summary>Creating for a model submits no category and leaves ownership to the backend.</summary>
    [Fact]
    public async Task CreateModel_UsesOnlyModelScope()
    {
        var handler = new RecordingHandler();
        await using var context = await CreateContext(handler);
        var page = context.Render<FieldPage>();
        var grid = page.FindComponent<Stub<GenericGrid<ReadDocumentFieldDefinitionDto>>>();
        await page.InvokeAsync(() => grid.Instance.Parameters.Get(p => p.OnActionHeaderClick).InvokeAsync());
        page.Find("#definition-create-model").Click();
        var editor = page.FindComponent<Stub<GenericEdit<CreateModelScopedDocumentFieldDefinitionEditModel>>>();
        var model = new CreateModelScopedDocumentFieldDefinitionEditModel { FieldKey = "Date", LabelKey = "Field.Date", PrebuiltDocumentModelId = Guid.NewGuid(), CategoryId = Guid.NewGuid() };
        await page.InvokeAsync(() => editor.Instance.Parameters.Get(p => p.OnSaved).InvokeAsync(model));
        var request = Assert.Single(handler.Requests);
        Assert.Equal(model.PrebuiltDocumentModelId.ToString(), request.Body!.Value.GetProperty("prebuiltDocumentModelId").GetString());
        Assert.Equal(JsonValueKind.Null, request.Body.Value.GetProperty("categoryId").ValueKind);
        Assert.False(request.Body.Value.TryGetProperty("tenantId", out _));
        Assert.False(EditField.FromProperty(typeof(CreateModelScopedDocumentFieldDefinitionEditModel).GetProperty("CategoryId")!).Visible);
    }

    /// <summary>Editing preserves identity and field path while allowing category changes and comment updates.</summary>
    [Fact]
    public async Task CategoryEdit_PreservesImmutableDataAndWritesCompletePayload()
    {
        var id = Guid.NewGuid();
        var category = Guid.NewGuid();
        var definition = new ReadDocumentFieldDefinitionDto { Id = id, CategoryId = category, FieldKey = "InvoiceDate", LabelKey = "Old", Comment = "old" };
        var handler = new RecordingHandler { GetResult = definition };
        await using var context = await CreateContext(handler);
        var page = context.Render<FieldPage>();
        var grid = page.FindComponent<Stub<GenericGrid<ReadDocumentFieldDefinitionDto>>>();
        await page.InvokeAsync(() => grid.Instance.Parameters.Get(p => p.OnEditAction).InvokeAsync(id));
        var editor = page.FindComponent<Stub<GenericEdit<DocumentFieldDefinitionEditModel>>>();
        var model = new DocumentFieldDefinitionEditModel();
        editor.Instance.Parameters.Get(p => p.InitializeNewItem)!(model);
        Assert.Equal("old", model.Comment);
        model.FieldKey = "ChangedByClient";
        model.CategoryId = Guid.NewGuid();
        model.LabelKey = "New";
        model.Comment = "updated";
        await page.InvokeAsync(() => editor.Instance.Parameters.Get(p => p.OnSaved).InvokeAsync(model));

        var put = Assert.Single(handler.Requests.Where(r => r.Method == HttpMethod.Put));
        Assert.Equal($"/api/DocumentFieldDefinition/{id}", put.Path);
        Assert.Equal("InvoiceDate", put.Body!.Value.GetProperty("fieldKey").GetString());
        Assert.Equal(model.CategoryId.ToString(), put.Body.Value.GetProperty("categoryId").GetString());
        Assert.Equal(JsonValueKind.Null, put.Body.Value.GetProperty("prebuiltDocumentModelId").ValueKind);
        Assert.Equal("updated", put.Body.Value.GetProperty("comment").GetString());
        Assert.False(put.Body.Value.TryGetProperty("tenantId", out _));
    }

    /// <summary>A model-scoped definition cannot be switched to a category and failed saves stay open.</summary>
    [Fact]
    public async Task ModelEdit_FailedPutKeepsEditorAndCannotChangeScope()
    {
        var id = Guid.NewGuid();
        var modelId = Guid.NewGuid();
        var handler = new RecordingHandler { GetResult = new() { Id = id, PrebuiltDocumentModelId = modelId, FieldKey = "Date", LabelKey = "Label", Comment = "keep" }, WriteStatus = HttpStatusCode.Forbidden };
        await using var context = await CreateContext(handler);
        var page = context.Render<FieldPage>();
        var grid = page.FindComponent<Stub<GenericGrid<ReadDocumentFieldDefinitionDto>>>();
        await page.InvokeAsync(() => grid.Instance.Parameters.Get(p => p.OnEditAction).InvokeAsync(id));
        var editor = page.FindComponent<Stub<GenericEdit<ModelScopedDocumentFieldDefinitionEditModel>>>();
        var model = new ModelScopedDocumentFieldDefinitionEditModel();
        editor.Instance.Parameters.Get(p => p.InitializeNewItem)!(model);
        model.CategoryId = Guid.NewGuid();
        await Assert.ThrowsAsync<InvalidOperationException>(() => page.InvokeAsync(() => editor.Instance.Parameters.Get(p => p.OnSaved).InvokeAsync(model)));

        var put = Assert.Single(handler.Requests.Where(r => r.Method == HttpMethod.Put));
        Assert.Equal(modelId.ToString(), put.Body!.Value.GetProperty("prebuiltDocumentModelId").GetString());
        Assert.Equal(JsonValueKind.Null, put.Body.Value.GetProperty("categoryId").ValueKind);
        Assert.Equal("keep", put.Body.Value.GetProperty("comment").GetString());
        Assert.Single(page.FindComponents<Stub<GenericEdit<ModelScopedDocumentFieldDefinitionEditModel>>>());
        Assert.False(EditField.FromProperty(typeof(ModelScopedDocumentFieldDefinitionEditModel).GetProperty("CategoryId")!).Visible);
        Assert.True(EditField.FromProperty(typeof(DocumentFieldDefinitionEditModel).GetProperty("FieldKey")!).ReadOnly);
        Assert.False(EditField.FromProperty(typeof(CreateDocumentFieldDefinitionEditModel).GetProperty("FieldKey")!).ReadOnly);
    }

    /// <summary>The actual editor retains unsaved changes and remains retryable after a failed PUT.</summary>
    [Fact]
    public async Task RealEditor_FailedSaveRetainsChangesAndAllowsRetry()
    {
        var id = Guid.NewGuid();
        var handler = new RecordingHandler { GetResult = new() { Id = id, CategoryId = Guid.NewGuid(), FieldKey = "Date", LabelKey = "Before" }, WriteStatus = HttpStatusCode.Forbidden };
        await using var context = await CreateContext(handler, realCategoryEditor: true);
        context.Render<MudPopoverProvider>();
        var page = context.Render<FieldPage>();
        var grid = page.FindComponent<Stub<GenericGrid<ReadDocumentFieldDefinitionDto>>>();
        await page.InvokeAsync(() => grid.Instance.Parameters.Get(p => p.OnEditAction).InvokeAsync(id));
        var language = context.Services.GetRequiredService<LanguageService>();
        var label = page.FindComponents<MudTextField<string>>().Single(field => field.Instance.Label == language.T("DocumentFieldDefinition.LabelKey"));
        await label.InvokeAsync(() => label.Instance.ValueChanged.InvokeAsync("After"));
        page.Find("form").Submit();
        page.WaitForAssertion(() => Assert.Contains(handler.Requests, r => r.Method == HttpMethod.Put));
        page.WaitForAssertion(() => Assert.Equal("After", page.FindComponents<MudTextField<string>>().Single(field => field.Instance.Label == language.T("DocumentFieldDefinition.LabelKey")).Instance.Value));
        page.WaitForAssertion(() => Assert.False(page.Find("button[type=submit]").HasAttribute("disabled")));
        handler.WriteStatus = HttpStatusCode.NoContent;
        page.Find("form").Submit();
        page.WaitForAssertion(() => Assert.Equal(2, handler.Requests.Count(r => r.Method == HttpMethod.Put)));
        page.WaitForAssertion(() => Assert.Single(page.FindComponents<Stub<GenericGrid<ReadDocumentFieldDefinitionDto>>>()));
    }

    /// <summary>An in-flight save cannot be cancelled into a different editor.</summary>
    [Fact]
    public async Task Saving_CannotCancelUntilResponseArrives()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new RecordingHandler { WriteGate = gate };
        await using var context = await CreateContext(handler);
        var page = context.Render<FieldPage>();
        var grid = page.FindComponent<Stub<GenericGrid<ReadDocumentFieldDefinitionDto>>>();
        await page.InvokeAsync(() => grid.Instance.Parameters.Get(p => p.OnActionHeaderClick).InvokeAsync());
        page.Find("#definition-create-category").Click();
        var editor = page.FindComponent<Stub<GenericEdit<CreateDocumentFieldDefinitionEditModel>>>();
        var model = new CreateDocumentFieldDefinitionEditModel { CategoryId = Guid.NewGuid(), FieldKey = "Date", LabelKey = "Label" };
        var save = page.InvokeAsync(() => editor.Instance.Parameters.Get(p => p.OnSaved).InvokeAsync(model));
        page.WaitForAssertion(() => Assert.Single(handler.Requests));
        await page.InvokeAsync(() => editor.Instance.Parameters.Get(p => p.OnCancelled).InvokeAsync());
        Assert.Single(page.FindComponents<Stub<GenericEdit<CreateDocumentFieldDefinitionEditModel>>>());
        gate.SetResult();
        await save;
        page.WaitForAssertion(() => Assert.Single(page.FindComponents<Stub<GenericGrid<ReadDocumentFieldDefinitionDto>>>()));
    }

    /// <summary>The grid's confirmed delete uses the base endpoint, not the joined query endpoint.</summary>
    [Fact]
    public async Task Delete_UsesBaseEndpoint()
    {
        var handler = new RecordingHandler();
        await using var context = await CreateContext(handler);
        var page = context.Render<FieldPage>();
        var grid = page.FindComponent<Stub<GenericGrid<ReadDocumentFieldDefinitionDto>>>();
        var id = Guid.NewGuid();
        await page.InvokeAsync(() => grid.Instance.Parameters.Get(p => p.OnDeleteAction).InvokeAsync(new ReadDocumentFieldDefinitionDto { Id = id }));
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal($"/api/DocumentFieldDefinition/{id}", request.Path);
    }

    private static async Task<BunitContext> CreateContext(RecordingHandler handler, bool realCategoryEditor = false)
    {
        var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var builder = WebApplication.CreateBuilder();
        global::DocumentNavi.ServiceExtensions.ServiceRegistration.AddAppServices(builder);
        foreach (var descriptor in builder.Services)
            if (descriptor.ServiceType != typeof(IJSRuntime) && descriptor.ServiceType != typeof(NavigationManager))
                context.Services.Add(descriptor);
        context.ComponentFactories.AddStub<GenericGrid<ReadDocumentFieldDefinitionDto>>();
        context.ComponentFactories.AddStub<GenericEdit<CreateDocumentFieldDefinitionEditModel>>();
        context.ComponentFactories.AddStub<GenericEdit<CreateModelScopedDocumentFieldDefinitionEditModel>>();
        if (!realCategoryEditor)
            context.ComponentFactories.AddStub<GenericEdit<DocumentFieldDefinitionEditModel>>();
        context.ComponentFactories.AddStub<GenericEdit<ModelScopedDocumentFieldDefinitionEditModel>>();
        var editProvider = new Mock<IEditDataProvider>();
        editProvider.Setup(p => p.GetReferenceDataAsync<JsonElement>(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Array.Empty<ReferenceDataOption<JsonElement>>());
        context.Services.AddScoped(_ => editProvider.Object);
        context.Services.AddScoped(sp => new UserAuthenticatedHttpClient(
            new HttpClient(handler) { BaseAddress = new Uri("https://localhost/") }, sp.GetRequiredService<CurrentUserService>()));
        var currentUser = context.Services.GetRequiredService<CurrentUserService>();
        await currentUser.SetAuthenticatedAsync("test-token", null, roles: ["user"], isDevelopmentAuthentication: true);
        var language = context.Services.GetRequiredService<LanguageService>();
        language.GetType().GetMethod("SetTenantId", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.Invoke(language, ["DocumentNavi"]);
        return context;
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public ReadDocumentFieldDefinitionDto? GetResult { get; set; }
        public HttpStatusCode WriteStatus { get; set; } = HttpStatusCode.NoContent;
        public TaskCompletionSource? WriteGate { get; set; }
        public List<(HttpMethod Method, string Path, JsonElement? Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            JsonElement? body = request.Content is null ? null : JsonDocument.Parse(await request.Content.ReadAsStringAsync(cancellationToken)).RootElement.Clone();
            Requests.Add((request.Method, request.RequestUri!.AbsolutePath, body));
            if (request.Method != HttpMethod.Get && WriteGate is not null)
                await WriteGate.Task.WaitAsync(cancellationToken);
            return request.Method == HttpMethod.Get
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(GetResult) }
                : new HttpResponseMessage(WriteStatus);
        }
    }
}
