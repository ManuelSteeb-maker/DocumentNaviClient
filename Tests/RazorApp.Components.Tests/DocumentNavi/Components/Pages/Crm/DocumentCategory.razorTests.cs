using Bunit;
using Bunit.TestDoubles;
using DocumentNavi.ServiceExtensions;
using DocumentNavi.Services.Crm;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Moq;
using MudBlazor;
using Razor.Cqrs;
using Razor.Services;
using System.Reflection;
using DocumentNavi.Models.Crm;
using CategoriesPage = global::DocumentNavi.Components.Pages.Crm.DocumentAi.Administration.DocumentCategory;
using CategoryCrud = Razor.Components.GenericCrud.CrudPage<DocumentNavi.Models.Crm.ReadDocumentCategoryDto, DocumentNavi.Models.Crm.DocumentCategoryEditModel>;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;

/// <summary>Tests document category page rendering, route, and authorization.</summary>
public sealed class DocumentCategoryRazorTests
{
    /// <summary>Verifies admins get the CRUD grid with the category endpoints and selection-based review toolbar.</summary>
    [Fact]
    public async Task Render_AdminPage_ShowsCrudWithSelectionAndReviewToolbar()
    {
        await using var context = await CreateContext(role: "admin");

        var page = context.Render<CategoriesPage>();

        Assert.Equal("admin", typeof(CategoriesPage).GetCustomAttribute<AuthorizeAttribute>()!.Roles);
        Assert.Equal("/crm/documents/admin/category", typeof(CategoriesPage).GetCustomAttribute<RouteAttribute>()!.Template);

        var parameters = page.FindComponent<Stub<CategoryCrud>>().Instance.Parameters;
        Assert.True(parameters.Get(component => component.EnableSelectionColumn));
        Assert.True(parameters.Get(component => component.EnableCreateAction));
        Assert.True(parameters.Get(component => component.EnableEditAction));
        Assert.True(parameters.Get(component => component.EnableDeleteAction));
        Assert.NotNull(parameters.Get(component => component.ToolbarContent));
        Assert.Equal("api/DocumentCategory/categoriesFilter", parameters.Get(component => component.FilterEndpoint));
        var dropdownFilter = Assert.Single(parameters.Get(component => component.DropdownFilters));
        Assert.Equal("ModelId", dropdownFilter.ColumnName);
        Assert.Equal("api/PrebuiltDocumentModel", dropdownFilter.ApiEndpoint);
        Assert.Equal("modelId", dropdownFilter.FilterKey);
        Assert.Equal("api/DocumentCategory", parameters.Get(component => component.GetEndpoint));
        Assert.Equal("api/DocumentCategory", parameters.Get(component => component.SaveEndpoint));
    }

    /// <summary>Verifies users without admin role see authorization feedback and no category controls.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("viewer")]
    public async Task Authorization_WithoutAdmin_HidesCrud(string? role)
    {
        await using var context = await CreateContext(role: role);

        var page = context.Render<CategoriesPage>();

        Assert.Empty(page.FindComponents<Stub<CategoryCrud>>());
        Assert.Contains(Translate(context, "Documents.Error.Authorization"), page.FindComponent<MudAlert>().Markup);
    }

    /// <summary>Verifies approval sends one bulk request with only the AI-suggested category identifiers.</summary>
    [Fact]
    public async Task ApproveSelected_SendsBulkApprovalForAiSuggestedCategoriesOnly()
    {
        var aiId = Guid.NewGuid();
        var manualId = Guid.NewGuid();
        var provider = new Mock<ICqrsDataProvider>();
        await using var context = await CreateContext(role: "admin", provider);
        var page = context.Render<CategoriesPage>();
        var instance = page.Instance;
        SetSelection(instance, [CreateCategory(aiId, isAiSuggested: true), CreateCategory(manualId, isAiSuggested: false)]);

        await page.InvokeAsync(() => InvokePrivate(instance, "ApproveSelectedAsync"));

        provider.Verify(p => p.SendAsync<object>(
            "api/DocumentCategory/bulk-approve",
            HttpMethod.Post,
            It.Is<object?>(body => ExtractIds(body).SequenceEqual(new[] { aiId })),
            It.IsAny<IReadOnlyDictionary<string, string?>?>(),
            It.IsAny<CancellationToken>()), Times.Once);
        provider.Verify(p => p.SendAsync<object>(
            It.Is<string>(url => url.StartsWith("api/DocumentCategory/") && url != "api/DocumentCategory/bulk-approve"),
            It.IsAny<HttpMethod>(),
            It.IsAny<object?>(),
            It.IsAny<IReadOnlyDictionary<string, string?>?>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>Verifies approval with no AI-suggested selection sends no request.</summary>
    [Fact]
    public async Task ApproveSelected_OnlyManualCategories_SendsNothing()
    {
        var provider = new Mock<ICqrsDataProvider>();
        await using var context = await CreateContext(role: "admin", provider);
        var page = context.Render<CategoriesPage>();
        var instance = page.Instance;
        SetSelection(instance, [CreateCategory(Guid.NewGuid(), isAiSuggested: false)]);

        await page.InvokeAsync(() => InvokePrivate(instance, "ApproveSelectedAsync"));

        provider.Verify(p => p.SendAsync<object>(
            It.IsAny<string>(), It.IsAny<HttpMethod>(), It.IsAny<object?>(),
            It.IsAny<IReadOnlyDictionary<string, string?>?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>Verifies open proposals are loaded for admins and dismissing one removes it from the list.</summary>
    [Fact]
    public async Task Proposals_AreLoadedForAdmin_AndDismissRemovesCard()
    {
        var proposal = new AiCategoryProposalDto
        {
            Id = Guid.NewGuid(),
            Name = "Proposed",
            Key = "PROPOSED",
            SimilarCategories = []
        };
        await using var context = await CreateContext(role: "admin");
        var proposalClient = context.Services.GetRequiredService<IAiCategoryProposalClient>();
        Mock.Get(proposalClient).Setup(c => c.GetOpenProposalsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([proposal]);

        var page = context.Render<CategoriesPage>();
        var instance = page.Instance;
        await page.InvokeAsync(() => InvokePrivate(instance, "LoadProposalsAsync"));

        Assert.Single(GetField<IReadOnlyList<AiCategoryProposalDto>>(instance, "proposals"));

        await page.InvokeAsync(() => InvokeDismiss(instance, proposal.Id));

        Assert.Empty(GetField<IReadOnlyList<AiCategoryProposalDto>>(instance, "proposals"));
    }

    /// <summary>Verifies the proposal loading error is captured without breaking the page.</summary>
    [Fact]
    public async Task Proposals_WhenLoadingFails_SetsProposalsError()
    {
        await using var context = await CreateContext(role: "admin");
        var proposalClient = context.Services.GetRequiredService<IAiCategoryProposalClient>();
        Mock.Get(proposalClient).Setup(c => c.GetOpenProposalsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("unavailable"));

        var page = context.Render<CategoriesPage>();
        var instance = page.Instance;
        await page.InvokeAsync(() => InvokePrivate(instance, "LoadProposalsAsync"));

        Assert.NotNull(GetField<string?>(instance, "proposalsError"));
    }

    private static ReadDocumentCategoryDto CreateCategory(Guid id, bool isAiSuggested) => new()
    {
        Id = id,
        Key = "KEY",
        Name = "Name",
        IsAiSuggested = isAiSuggested,
        ApprovalStatus = DocumentApprovalStatus.Pending
    };

    private static T GetField<T>(CategoriesPage instance, string name) =>
        (T)typeof(CategoriesPage).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(instance)!;

    private static void InvokeDismiss(CategoriesPage instance, Guid proposalId) =>
        typeof(CategoriesPage).GetMethod("DismissProposal", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(instance, [proposalId]);

    private static void SetSelection(CategoriesPage instance, IReadOnlyList<ReadDocumentCategoryDto> items) =>
        typeof(CategoriesPage).GetField("selectedCategories", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(instance, items);

    private static Task InvokePrivate(CategoriesPage instance, string methodName) =>
        (Task)typeof(CategoriesPage).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(instance, null)!;

    private static IEnumerable<Guid> ExtractIds(object? body) =>
        (IEnumerable<Guid>)body!.GetType().GetProperty("Ids")!.GetValue(body)!;

    private static string Translate(BunitContext context, string key) =>
        context.Services.GetRequiredService<LanguageService>().T(key);

    private static async Task<BunitContext> CreateContext(string? role, Mock<ICqrsDataProvider>? provider = null)
    {
        var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var builder = WebApplication.CreateBuilder();
        global::DocumentNavi.ServiceExtensions.ServiceRegistration.AddAppServices(builder);

        foreach (var descriptor in builder.Services)
        {
            if (descriptor.ServiceType != typeof(IJSRuntime) && descriptor.ServiceType != typeof(NavigationManager))
                context.Services.Add(descriptor);
        }

        context.ComponentFactories.AddStub<CategoryCrud>();
        global::RazorApp.Components.Tests.Support.TestAuthorizationBackend.Register(context.Services, role);

        if (provider is not null)
            context.Services.AddSingleton(provider.Object);

        var proposalClient = new Mock<IAiCategoryProposalClient>();
        proposalClient.Setup(c => c.GetOpenProposalsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        context.Services.AddSingleton(proposalClient.Object);

        var language = context.Services.GetRequiredService<LanguageService>();
        var setTenant = language.GetType().GetMethod("SetTenantId",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.NotNull(setTenant);
        setTenant.Invoke(language, ["DocumentNavi"]); // todo: Check tenant handling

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
            ["sub"] = "category-test-user",
            ["preferred_username"] = "category-tests",
            ["role"] = role,
            ["roles"] = new[] { role },
            ["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"] = role,
            ["realm_access"] = new { roles = new[] { role } },
            ["exp"] = 4102444800L
        });

        var token = $"{Base64Url("""{"alg":"none","typ":"JWT"}""")}.{Base64Url(payload)}.";
        context.Services.GetRequiredService<global::RazorApp.Components.Tests.Support.TestAuthorizationBackend>().Token = token;
        var currentUser = context.Services.GetRequiredService<CurrentUserService>();
        await currentUser.SetAuthenticatedAsync(token, token, "category-tests");
        Assert.True(currentUser.IsAuthenticated);
        Assert.True(await currentUser.IsInRole(role));
    }
}
