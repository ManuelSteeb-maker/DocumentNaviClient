using System.Reflection;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages;

/// <summary>
/// Interaction-oriented tests for DocumentNavi Razor pages.
/// </summary>
public class DocumentNaviRazorPagesInteractionTests
{
    /// <summary>
    /// Verifies that each page contains at least one interactive markup element.
    /// </summary>
    /// <param name="relativePath">Path to the Razor page file.</param>
    /// <param name="expectedInteractive">Whether the page is expected to contain interactive markup.</param>
    [Theory]
    [MemberData(nameof(PageInteractionData))]
    public void RazorPage_InteractiveMarkup_MatchesExpectation(string relativePath, bool expectedInteractive)
    {
        var content = File.ReadAllText(GetRepoPath(relativePath));

        var hasInteraction = content.Contains("@onclick", StringComparison.Ordinal)
            || content.Contains("EditForm", StringComparison.Ordinal)
            || content.Contains("MudButton", StringComparison.Ordinal)
            || content.Contains("<button", StringComparison.OrdinalIgnoreCase)
            || content.Contains("<a ", StringComparison.OrdinalIgnoreCase)
            || content.Contains("MudTabs", StringComparison.Ordinal)
            || content.Contains("MudExpansionPanel", StringComparison.Ordinal)
            || content.Contains("GenericGrid", StringComparison.Ordinal)
            || content.Contains("CrudPage", StringComparison.Ordinal);

        Assert.Equal(expectedInteractive, hasInteraction);
    }

    /// <summary>
    /// Verifies that pages with explicit interaction handlers expose those methods.
    /// </summary>
    /// <param name="componentType">The compiled component type.</param>
    /// <param name="methodName">Expected private interaction method name.</param>
    [Theory]
    [MemberData(nameof(InteractionHandlerData))]
    public void RazorPage_WithHandlers_HasExpectedInteractionMethod(Type componentType, string methodName)
    {
        var method = componentType.GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.NotNull(method);
    }

    /// <summary>
    /// Gets DocumentNavi page file interaction expectations.
    /// </summary>
    public static TheoryData<string, bool> PageInteractionData => new()
    {
        { "DocumentNavi/Components/Pages/About.razor", true },
        { "DocumentNavi/Components/Pages/Administration/Admin.razor", false },
        { "DocumentNavi/Components/Pages/Contact.razor", true },
        { "DocumentNavi/Components/Pages/Crm/Customer.razor", true },
        { "DocumentNavi/Components/Pages/Error.razor", false },
        { "DocumentNavi/Components/Pages/Faq.razor", true },
        { "DocumentNavi/Components/Pages/Home.razor", true },
        { "DocumentNavi/Components/Pages/Login.razor", true },
        { "DocumentNavi/Components/Pages/Masterdata/Translation/LocalizationAdmin.razor", true },
        { "DocumentNavi/Components/Pages/Masterdata/Translation/MissingLocalizationAdmin.razor", true },
        { "DocumentNavi/Components/Pages/Crm/DocumentAi/DocumentReleasedData.razor", true },
        { "DocumentNavi/Components/Pages/Crm/DocumentAi/Administration/DocumentQualityOperations.razor", true },
        { "DocumentNavi/Components/Pages/NotFound.razor", false },
        { "DocumentNavi/Components/Pages/Register.razor", true },
    };

    /// <summary>
    /// Gets DocumentNavi interaction handlers to verify.
    /// </summary>
    public static TheoryData<Type, string> InteractionHandlerData => new()
    {
        { typeof(global::DocumentNavi.Components.Pages.About), "OpenLightbox" },
        { typeof(global::DocumentNavi.Components.Pages.About), "CloseLightbox" },
        { typeof(global::DocumentNavi.Components.Pages.Contact), "HandleSubmit" },
        { typeof(global::DocumentNavi.Components.Pages.Login), "HandleLogin" },
        { typeof(global::DocumentNavi.Components.Pages.Register), "HandleRegister" },
        { typeof(global::DocumentNavi.Components.Pages.Masterdata.Translation.MissingLocalizationAdmin), "CreateMissingTranslationAsync" },
        { typeof(global::DocumentNavi.Components.Pages.Masterdata.Translation.MissingLocalizationAdmin), "OpenDialog" },
    };

    private static string GetRepoPath(string relativePath)
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        while (current is not null)
        {
            var hasSolution = File.Exists(Path.Combine(current.FullName, "DocumentNaviClient.slnx"));
            var hasProject = File.Exists(Path.Combine(current.FullName, "DocumentNavi", "DocumentNavi.csproj"));

            if (hasSolution && hasProject)
            {
                return Path.Combine(current.FullName, relativePath.Replace('/', Path.DirectorySeparatorChar));
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Repository root could not be located from test base directory.");
    }
}
