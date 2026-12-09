using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using System.Reflection;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Administration;

/// <summary>
/// Metadata smoke tests for the authorization management administration page.
/// </summary>
public sealed class AuthorizationManagementRazorTests
{
    /// <summary>
    /// Verifies the page requires authentication without requiring the admin role.
    /// </summary>
    [Fact]
    public void Page_HasExpectedRoute_AndRequiresAuthentication()
    {
        var pageType = typeof(global::DocumentNavi.Components.Pages.Administration.PermissionManagement.AuthorizationManagement);

        var route = pageType.GetCustomAttribute<RouteAttribute>(inherit: false);
        var authorize = pageType.GetCustomAttribute<AuthorizeAttribute>(inherit: false);

        Assert.NotNull(route);
        Assert.Equal("/administration/authorization-management", route!.Template);
        Assert.NotNull(authorize);
        Assert.Null(authorize!.Roles);
        Assert.Null(authorize.Policy);
    }

    /// <summary>
    /// Verifies the menu key is wired for navigation discovery.
    /// </summary>
    [Fact]
    public void Page_HasExpectedMenuKey()
    {
        var pageType = typeof(global::DocumentNavi.Components.Pages.Administration.PermissionManagement.AuthorizationManagement);

        var menuAttribute = pageType.CustomAttributes
            .SingleOrDefault(attribute => attribute.AttributeType.Name == "MenuAttribute");

        Assert.NotNull(menuAttribute);
        var keyArgument = menuAttribute!.ConstructorArguments.FirstOrDefault();
        Assert.Equal("Nav.AuthorizationManagement", keyArgument.Value as string);
    }

    /// <summary>
    /// Verifies the component type can be instantiated.
    /// </summary>
    [Fact]
    public void Page_CanBeConstructed()
    {
        var instance = Activator.CreateInstance(typeof(global::DocumentNavi.Components.Pages.Administration.PermissionManagement.AuthorizationManagement));

        Assert.NotNull(instance);
        Assert.IsAssignableFrom<IComponent>(instance);
    }
}
