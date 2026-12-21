using Bunit;
using Bunit.TestDoubles;
using DocumentNavi.Services.Documents;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using MudBlazor;
using MudBlazor.Services;
using Razor.Components;
using Razor.Components.Layout;
using Razor.Services;
using System.Reflection;
using System.Security.Claims;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Layout;

/// <summary>
/// Tests for <see cref="global::DocumentNavi.Components.Layout.MainLayout"/>.
/// </summary>
public class MainLayoutTests
{
    /// <summary>
    /// Verifies that the layout component can be instantiated.
    /// </summary>
    [Fact]
    public void MainLayout_CanBeConstructed()
    {
        var instance = Activator.CreateInstance(typeof(global::DocumentNavi.Components.Layout.MainLayout));

        Assert.NotNull(instance);
        Assert.IsAssignableFrom<LayoutComponentBase>(instance);
    }

    /// <summary>
    /// Verifies that the layout declares an asynchronous language change handler.
    /// </summary>
    [Fact]
    public void MainLayout_DeclaresChangeLanguageHandler()
    {
        var method = typeof(global::DocumentNavi.Components.Layout.MainLayout)
            .GetMethod("ChangeLanguage", BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.NotNull(method);
        Assert.Equal(typeof(Task), method!.ReturnType);

        var parameters = method.GetParameters();
        Assert.Single(parameters);
        Assert.Equal(typeof(string), parameters[0].ParameterType);
    }

    /// <summary>
    /// Verifies icon resolver mapping returns distinct values for configured and fallback items.
    /// </summary>
    [Fact]
    public void MainLayout_IconResolver_MapsKnownAndFallbackTitles()
    {
        var instance = new global::DocumentNavi.Components.Layout.MainLayout();
        var field = typeof(global::DocumentNavi.Components.Layout.MainLayout)
            .GetField("IconResolver", BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.NotNull(field);
        var resolver = field!.GetValue(instance) as Delegate;
        Assert.NotNull(resolver);

        var itemType = resolver!.Method.GetParameters()[0].ParameterType;

        var contactItem = Activator.CreateInstance(itemType);
        var aboutItem = Activator.CreateInstance(itemType);
        var fallbackItem = Activator.CreateInstance(itemType);

        Assert.NotNull(contactItem);
        Assert.NotNull(aboutItem);
        Assert.NotNull(fallbackItem);

        SetTitle(itemType, contactItem!, "Nav.Contact");
        SetTitle(itemType, aboutItem!, "Nav.About");
        SetTitle(itemType, fallbackItem!, "Other.Title");

        var contactIcon = resolver.DynamicInvoke(contactItem) as string;
        var aboutIcon = resolver.DynamicInvoke(aboutItem) as string;
        var fallbackIcon = resolver.DynamicInvoke(fallbackItem) as string;

        Assert.False(string.IsNullOrWhiteSpace(contactIcon));
        Assert.False(string.IsNullOrWhiteSpace(aboutIcon));
        Assert.False(string.IsNullOrWhiteSpace(fallbackIcon));

        Assert.NotEqual(contactIcon, aboutIcon);
        Assert.NotEqual(contactIcon, fallbackIcon);
        Assert.NotEqual(aboutIcon, fallbackIcon);
    }

    /// <summary>
    /// Verifies that language switch and document workspace shell markup are present in the Razor file.
    /// </summary>
    [Fact]
    public void MainLayout_RazorMarkup_ContainsLanguageSwitchAndWorkspaceShellBindings()
    {
        var content = File.ReadAllText(GetRepoPath("DocumentNavi/Components/Layout/MainLayout.razor"));

        Assert.Contains("ChangeLanguage(\"de-DE\")", content, StringComparison.Ordinal);
        Assert.Contains("ChangeLanguage(\"zh-CN\")", content, StringComparison.Ordinal);
        Assert.Contains("ResponsiveAutoMenuNav", content, StringComparison.Ordinal);
    }

    /// <summary>Restores the saved mode and passes both palettes to the framework provider.</summary>
    [Theory]
    [InlineData(null, false)]
    [InlineData("light", false)]
    [InlineData("dark", true)]
    public async Task Theme_RestoresSavedModeAndConfiguresPalettes(string? stored, bool dark)
    {
        await using var context = CreateLayoutContext();
        context.JSInterop.Setup<string?>("localStorage.getItem", "documentNavi.theme").SetResult(stored);

        var layout = context.Render<global::DocumentNavi.Components.Layout.MainLayout>();
        var bootstrap = layout.FindComponent<Stub<AppBootstrap>>();
        layout.WaitForAssertion(() => Assert.Equal(dark, bootstrap.Instance.Parameters.Get(p => p.IsDarkMode)));
        var theme = bootstrap.Instance.Parameters.Get(p => p.Theme);
        Assert.NotNull(theme);
        Assert.Equal(new PaletteLight { Primary = "#6d28d9" }.Primary, theme!.PaletteLight.Primary);
        Assert.Equal(new PaletteDark { Primary = "#b590ff" }.Primary, theme.PaletteDark.Primary);
        Assert.NotNull(layout.Find(dark ? ".lily-layout.lily-dark" : ".lily-layout.lily-light"));
        Assert.False(layout.Find(".lily-theme-btn").HasAttribute("disabled"));
    }

    /// <summary>Switching updates the framework and layout and persists the new choice.</summary>
    [Fact]
    public async Task Theme_ToggleUpdatesProviderAndPersistsChoice()
    {
        await using var context = CreateLayoutContext();
        context.JSInterop.Setup<string?>("localStorage.getItem", "documentNavi.theme").SetResult("dark");
        var save = context.JSInterop.SetupVoid("localStorage.setItem", "documentNavi.theme", "light");
        save.SetVoidResult();
        var layout = context.Render<global::DocumentNavi.Components.Layout.MainLayout>();
        var bootstrap = layout.FindComponent<Stub<AppBootstrap>>();
        layout.WaitForAssertion(() => Assert.True(bootstrap.Instance.Parameters.Get(p => p.IsDarkMode)));

        await layout.Find(".lily-theme-btn").ClickAsync(new());

        Assert.False(bootstrap.Instance.Parameters.Get(p => p.IsDarkMode));
        Assert.Single(save.Invocations);
        Assert.NotNull(layout.Find(".lily-layout.lily-light"));
    }

    /// <summary>The switch cannot queue conflicting writes while a preference is being saved.</summary>
    [Fact]
    public async Task Theme_DisablesSwitchUntilSaveCompletes()
    {
        await using var context = CreateLayoutContext();
        context.JSInterop.Setup<string?>("localStorage.getItem", "documentNavi.theme").SetResult(null);
        var save = context.JSInterop.SetupVoid("localStorage.setItem", "documentNavi.theme", "dark");
        var layout = context.Render<global::DocumentNavi.Components.Layout.MainLayout>();
        var click = layout.Find(".lily-theme-btn").ClickAsync(new());

        layout.WaitForAssertion(() => Assert.True(layout.Find(".lily-theme-btn").HasAttribute("disabled")));
        Assert.True(layout.FindComponent<Stub<AppBootstrap>>().Instance.Parameters.Get(p => p.IsDarkMode));
        save.SetVoidResult();
        await click;
        Assert.False(layout.Find(".lily-theme-btn").HasAttribute("disabled"));
    }

    /// <summary>Provider mode notifications also update the app shell.</summary>
    [Fact]
    public async Task Theme_ProviderModeChangeUpdatesShell()
    {
        await using var context = CreateLayoutContext();
        context.JSInterop.Setup<string?>("localStorage.getItem", "documentNavi.theme").SetResult(null);
        var layout = context.Render<global::DocumentNavi.Components.Layout.MainLayout>();
        var bootstrap = layout.FindComponent<Stub<AppBootstrap>>();

        await layout.InvokeAsync(() => bootstrap.Instance.Parameters.Get(p => p.IsDarkModeChanged).InvokeAsync(true));

        Assert.True(bootstrap.Instance.Parameters.Get(p => p.IsDarkMode));
        Assert.NotNull(layout.Find(".lily-layout.lily-dark"));
    }

    /// <summary>Storage failures leave switching available and show a warning.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Theme_StorageFailureKeepsSwitchUsableAndReportsWarning(bool failOnRead)
    {
        await using var context = CreateLayoutContext();
        var read = context.JSInterop.Setup<string?>("localStorage.getItem", "documentNavi.theme");
        if (failOnRead)
            read.SetException(new JSException("Storage unavailable"));
        else
            read.SetResult(null);
        var save = context.JSInterop.SetupVoid("localStorage.setItem", "documentNavi.theme", "dark");
        save.SetException(new JSException("Storage unavailable"));
        var layout = context.Render<global::DocumentNavi.Components.Layout.MainLayout>();
        layout.WaitForAssertion(() => Assert.False(layout.Find(".lily-theme-btn").HasAttribute("disabled")));
        if (failOnRead)
            Assert.Contains("Layout.Theme.StorageUnavailable", layout.Markup, StringComparison.Ordinal);

        await layout.Find(".lily-theme-btn").ClickAsync(new());

        Assert.True(layout.FindComponent<Stub<AppBootstrap>>().Instance.Parameters.Get(p => p.IsDarkMode));
        Assert.NotNull(layout.Find(".lily-layout.lily-dark"));
        Assert.Contains("Layout.Theme.StorageUnavailable", layout.Markup, StringComparison.Ordinal);
    }

    /// <summary>The real session exposes a full antiforgery-protected logout POST.</summary>
    [Fact]
    public async Task Authentication_AuthenticatedUserCanSubmitLogout()
    {
        await using var context = CreateLayoutContext();
        context.Services.AddSingleton<AntiforgeryStateProvider>(new TestAntiforgeryStateProvider());
        var user = context.Services.GetRequiredService<CurrentUserService>();
        user.SetPrincipal(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "alice")], "test")));

        var layout = context.Render<global::DocumentNavi.Components.Layout.MainLayout>();
        var menu = layout.Find(".lily-header-actions details.lily-user-menu");
        Assert.Equal("Layout.UserMenu.Label", menu.QuerySelector("summary")?.GetAttribute("aria-label"));
        Assert.Equal("alice", menu.QuerySelector(".lily-user-menu-name")?.TextContent);
        Assert.Equal("UserSettings.Title", menu.QuerySelector("a[href$='/user-settings']")?.TextContent);
        Assert.Empty(layout.FindAll(".lily-auth-actions"));
        var form = menu.QuerySelector("form[action$='/authentication/logout']");
        Assert.NotNull(form);
        Assert.Equal("post", form!.GetAttribute("method"));
        Assert.Equal("false", form.GetAttribute("data-enhance"));
        Assert.Equal("test-request-token", form.QuerySelector("input[name='__RequestVerificationToken']")?.GetAttribute("value"));
    }

    /// <summary>Anonymous users do not see a logout action.</summary>
    [Fact]
    public async Task Authentication_AnonymousUserHasNoLogoutForm()
    {
        await using var context = CreateLayoutContext();
        var layout = context.Render<global::DocumentNavi.Components.Layout.MainLayout>();
        var headerActions = layout.Find(".lily-header-actions");
        Assert.NotNull(headerActions.QuerySelector(".lily-lang-switch"));
        Assert.NotNull(headerActions.QuerySelector(".lily-theme-btn"));
        Assert.Empty(layout.FindAll(".lily-nav .lily-header-actions"));
        var actions = layout.Find(".lily-header-actions .lily-auth-actions");
        var login = actions.QuerySelector("a[href$='/authentication/login']");
        Assert.NotNull(login);
        Assert.Equal("false", login!.GetAttribute("data-enhance-nav"));
        Assert.Equal("Auth.LoginBtn", login.TextContent);
        Assert.Equal("Nav.Register", actions.QuerySelector("a[href$='/register']")?.TextContent);
        Assert.Empty(layout.FindAll("details.lily-user-menu"));
        Assert.Empty(layout.FindAll("form[action$='/authentication/logout']"));
    }

    /// <summary>The header reacts to session changes without waiting for the queue refresh.</summary>
    [Fact]
    public async Task Authentication_IdentityChangesReplaceHeaderActions()
    {
        await using var context = CreateLayoutContext();
        context.Services.AddSingleton<AntiforgeryStateProvider>(new TestAntiforgeryStateProvider());
        var user = context.Services.GetRequiredService<CurrentUserService>();
        var layout = context.Render<global::DocumentNavi.Components.Layout.MainLayout>();
        Assert.NotNull(layout.Find(".lily-auth-actions"));

        await layout.InvokeAsync(() => user.SetPrincipal(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "alice")], "test"))));
        layout.WaitForAssertion(() => Assert.NotNull(layout.Find("details.lily-user-menu")));
        Assert.Empty(layout.FindAll(".lily-auth-actions"));

        await layout.InvokeAsync(() => user.LogoutAsync());
        layout.WaitForAssertion(() => Assert.NotNull(layout.Find(".lily-auth-actions")));
        Assert.Empty(layout.FindAll("details.lily-user-menu"));
    }

    /// <summary>Development authentication does not offer a non-existent OIDC logout endpoint.</summary>
    [Fact]
    public async Task Authentication_DevelopmentUserHasAccountMenuWithoutOidcLogout()
    {
        await using var context = CreateLayoutContext();
        var user = context.Services.GetRequiredService<CurrentUserService>();
        await user.SetAuthenticatedAsync("dev-token", null, "DevUser", isDevelopmentAuthentication: true);

        var layout = context.Render<global::DocumentNavi.Components.Layout.MainLayout>();
        Assert.Equal("DevUser", layout.Find(".lily-user-menu-name").TextContent);
        Assert.NotNull(layout.Find(".lily-user-menu-content a[href$='/user-settings']"));
        Assert.Empty(layout.FindAll(".lily-auth-actions"));
        Assert.Empty(layout.FindAll("form[action$='/authentication/logout']"));
    }

    private sealed class TestAntiforgeryStateProvider : AntiforgeryStateProvider
    {
        public override AntiforgeryRequestToken GetAntiforgeryToken() => new("test-request-token", "__RequestVerificationToken");
    }

    private static BunitContext CreateLayoutContext()
    {
        var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddLogging();
        context.Services.AddMudServices();
        context.Services.AddHttpClient();
        context.Services.AddSingleton<MissingTranslationRecorder>();
        context.Services.AddSingleton(sp => new LanguageService(new HttpClient(), sp.GetRequiredService<ILogger<LanguageService>>(), sp.GetRequiredService<MissingTranslationRecorder>(), true));
        global::RazorApp.Components.Tests.Support.TestAuthorizationBackend.Register(context.Services);
        context.Services.AddScoped<CurrentUserService>();
        context.Services.AddScoped(sp => new Razor.Http.UserAuthenticatedHttpClient(
            sp.GetRequiredService<IHttpClientFactory>().CreateClient("AuthenticatedClient"),
            sp.GetRequiredService<CurrentUserService>(), sp.GetRequiredService<IUserAccessTokenProvider>()));
        context.Services.AddScoped<DocumentReviewQueueState>();
        context.ComponentFactories.AddStub<AppBootstrap>(parameters => builder => builder.AddContent(0, parameters.Get(p => p.ChildContent)));
        context.ComponentFactories.AddStub<ResponsiveAutoMenuNav>();
        return context;
    }

    private static void SetTitle(Type itemType, object target, string title)
    {
        var titleProperty = itemType.GetProperty("Title", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.NotNull(titleProperty);
        titleProperty!.SetValue(target, title);
    }

    private static string GetRepoPath(string relativePath)
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "DocumentNaviClient.slnx")))
            {
                return Path.Combine(current.FullName, relativePath.Replace('/', Path.DirectorySeparatorChar));
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Repository root could not be located from test base directory.");
    }
}
