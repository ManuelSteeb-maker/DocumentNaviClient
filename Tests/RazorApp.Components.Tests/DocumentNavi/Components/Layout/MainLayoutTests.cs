using Microsoft.AspNetCore.Components;
using System.Reflection;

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

        var customerItem = Activator.CreateInstance(itemType);
        var aboutItem = Activator.CreateInstance(itemType);
        var fallbackItem = Activator.CreateInstance(itemType);

        Assert.NotNull(customerItem);
        Assert.NotNull(aboutItem);
        Assert.NotNull(fallbackItem);

        SetTitle(itemType, customerItem!, "Nav.Customer");
        SetTitle(itemType, aboutItem!, "Nav.About");
        SetTitle(itemType, fallbackItem!, "Other.Title");

        var customerIcon = resolver.DynamicInvoke(customerItem) as string;
        var aboutIcon = resolver.DynamicInvoke(aboutItem) as string;
        var fallbackIcon = resolver.DynamicInvoke(fallbackItem) as string;

        Assert.False(string.IsNullOrWhiteSpace(customerIcon));
        Assert.False(string.IsNullOrWhiteSpace(aboutIcon));
        Assert.False(string.IsNullOrWhiteSpace(fallbackIcon));

        Assert.NotEqual(customerIcon, aboutIcon);
        Assert.NotEqual(customerIcon, fallbackIcon);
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
