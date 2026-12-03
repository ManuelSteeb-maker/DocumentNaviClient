using Microsoft.AspNetCore.Components;
using System.Reflection;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages;

/// <summary>
/// Route and construction smoke tests for DocumentNavi Razor pages.
/// </summary>
public class DocumentNaviRazorPagesRouteTests
{
    /// <summary>
    /// Verifies that each DocumentNavi page component declares the expected route template.
    /// </summary>
    /// <param name="componentType">The component type to inspect.</param>
    /// <param name="expectedRoute">The expected route template.</param>
    [Theory]
    [MemberData(nameof(PageRouteData))]
    public void PageComponent_HasExpectedRoute(Type componentType, string expectedRoute)
    {
        var route = componentType.GetCustomAttributes<RouteAttribute>(inherit: false).SingleOrDefault();

        Assert.NotNull(route);
        Assert.Equal(expectedRoute, route!.Template);
    }

    /// <summary>
    /// Verifies that each DocumentNavi page component can be instantiated.
    /// </summary>
    /// <param name="componentType">The component type to instantiate.</param>
    [Theory]
    [MemberData(nameof(PageTypes))]
    public void PageComponent_CanBeConstructed(Type componentType)
    {
        var instance = Activator.CreateInstance(componentType);

        Assert.NotNull(instance);
        Assert.IsAssignableFrom<IComponent>(instance);
    }

    /// <summary>
    /// Gets all DocumentNavi page types under Components/Pages.
    /// </summary>
    public static IEnumerable<object[]> PageTypes =>
        PageRouteData.Select(x => new object[] { x[0] });

    /// <summary>
    /// Gets DocumentNavi page type and route mappings.
    /// </summary>
    public static IEnumerable<object[]> PageRouteData =>
    [
        [typeof(global::DocumentNavi.Components.Pages.About), "/about"],
        [typeof(global::DocumentNavi.Components.Pages.Contact), "/contact"],
        [typeof(global::DocumentNavi.Components.Pages.Register), "/register"],
        [typeof(global::DocumentNavi.Components.Pages.Home), "/"],
        [typeof(global::DocumentNavi.Components.Pages.NotFound), "/not-found"],
        [typeof(global::DocumentNavi.Components.Pages.Faq), "/faq"],
        [typeof(global::DocumentNavi.Components.Pages.Administration.Admin), "/administration/admin"],
        [typeof(global::DocumentNavi.Components.Pages.Administration.PermissionManagement.AuthorizationManagement), "/administration/authorization-management"],
        [typeof(global::DocumentNavi.Components.Pages.Crm.Customer), "/crm/customers"],
        [typeof(global::DocumentNavi.Components.Pages.Error), "/Error"],
        [typeof(global::DocumentNavi.Components.Pages.Login), "/login"],
        [typeof(global::DocumentNavi.Components.Pages.Masterdata.Translation.MissingLocalizationAdmin), "/masterdata/translation/missinglocalization"],
        [typeof(global::DocumentNavi.Components.Pages.Masterdata.Translation.LocalizationAdmin), "/masterdata/translation/localization"],
        [typeof(global::DocumentNavi.Components.Pages.Crm.DocumentAi.DocumentReleasedData), "/crm/documents/released-data"],
        [typeof(global::DocumentNavi.Components.Pages.Crm.DocumentAi.Administration.DocumentQualityOperations), "/crm/documents/admin/quality-operations"],
    ];
}
