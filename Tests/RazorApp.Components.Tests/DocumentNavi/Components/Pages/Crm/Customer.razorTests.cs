using Microsoft.AspNetCore.Components;
using Razor.Components.GenericGrid;
using System.Collections;
using System.Reflection;
using DocumentNavi.Components.Pages.Crm;
using DocumentNavi.Models.Crm.Customer;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;

/// <summary>
/// Tests for <see cref="Customer"/> component code-behind.
/// </summary>
public class CustomerRazorTests
{
    private const BindingFlags InstanceNonPublic = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>
    /// Verifies component construction.
    /// </summary>
    [Fact]
    public void Constructor_WhenInvoked_DoesNotThrow()
    {
        var ex = Record.Exception(() => new Customer());

        Assert.Null(ex);
    }

    /// <summary>
    /// Verifies default state of dropdown filters.
    /// </summary>
    [Fact]
    public void Constructor_InitializesDropdownFiltersAsEmptyCollection()
    {
        var sut = new Customer();

        var value = GetPrivateField<IEnumerable>(sut, "DropdownFilters");

        Assert.NotNull(value);
        Assert.Empty(value!);
    }

    /// <summary>
    /// Verifies default state of address dropdown filters.
    /// </summary>
    [Fact]
    public void Constructor_InitializesAddressDropdownFiltersAsEmptyCollection()
    {
        var sut = new Customer();

        var value = GetPrivateField<IEnumerable>(sut, "AddressDropdownFilters");

        Assert.NotNull(value);
        Assert.Empty(value!);
    }

    /// <summary>
    /// Verifies default state of detail tabs.
    /// </summary>
    [Fact]
    public void Constructor_InitializesDetailTabsAsEmptyCollection()
    {
        var sut = new Customer();

        var value = GetPrivateField<IEnumerable>(sut, "DetailTabs");

        Assert.NotNull(value);
        Assert.Empty(value!);
    }

    /// <summary>
    /// Verifies declared field type for customer detail tabs.
    /// </summary>
    [Fact]
    public void DetailTabsField_HasExpectedType()
    {
        var field = typeof(Customer).GetField("DetailTabs", InstanceNonPublic);

        Assert.NotNull(field);
        Assert.Equal(typeof(IReadOnlyCollection<GridDetailTab<ExtendedCustomerDto>>), field!.FieldType);
    }

    /// <summary>
    /// Verifies edit section keys declared by component.
    /// </summary>
    [Fact]
    public void EditSections_WhenRead_ReturnsTwoExpectedKeys()
    {
        var sut = new Customer();
        var property = typeof(Customer).GetProperty("EditSections", InstanceNonPublic);

        Assert.NotNull(property);

        var value = property!.GetValue(sut) as IEnumerable;
        Assert.NotNull(value);

        var keys = new List<string?>();
        foreach (var section in value!)
        {
            var keyProperty = section!.GetType().GetProperty("Key");
            keys.Add(keyProperty?.GetValue(section) as string);
        }

        Assert.Equal(2, keys.Count);
        Assert.Contains("addresses-simple", keys);
        Assert.Contains("some_other_stuff", keys);
    }

    /// <summary>
    /// Verifies each edit section visibility delegate for empty and non-empty ids.
    /// </summary>
    [Fact]
    public void EditSections_IsVisible_EvaluatesExpectedForCustomerId()
    {
        var sut = new Customer();
        var sections = GetEditSections(sut);

        foreach (var section in sections)
        {
            var isVisibleProperty = section.GetType().GetProperty("IsVisible");
            Assert.NotNull(isVisibleProperty);
            var isVisible = isVisibleProperty!.GetValue(section) as Delegate;
            Assert.NotNull(isVisible);

            var emptyVisible = (bool)isVisible!.DynamicInvoke(new CustomerEditModel { Id = Guid.Empty })!;
            var idVisible = (bool)isVisible.DynamicInvoke(new CustomerEditModel { Id = Guid.NewGuid() })!;

            Assert.False(emptyVisible);
            Assert.True(idVisible);
        }
    }

    /// <summary>
    /// Verifies each edit section content template returns a render fragment.
    /// </summary>
    [Fact]
    public void EditSections_ContentTemplate_ReturnsRenderFragment()
    {
        var sut = new Customer();
        var sections = GetEditSections(sut);

        foreach (var section in sections)
        {
            var contentProperty = section.GetType().GetProperty("ContentTemplate");
            Assert.NotNull(contentProperty);
            var contentTemplate = contentProperty!.GetValue(section) as Delegate;
            Assert.NotNull(contentTemplate);

            var fragment = contentTemplate!.DynamicInvoke(new CustomerEditModel { Id = Guid.NewGuid() });
            Assert.NotNull(fragment);
            Assert.IsAssignableFrom<RenderFragment>(fragment);
        }
    }

    /// <summary>
    /// Verifies row-detail templates return render fragments for a customer.
    /// </summary>
    [Fact]
    public void RowDetailTemplates_ReturnRenderFragments()
    {
        var sut = new Customer();
        var customer = new ExtendedCustomerDto(
            Guid.NewGuid(),
            1,
            "Mr",
            "Doe",
            "John",
            "Acme",
            "desc",
            "cash",
            10m,
            true);

        var ordersTemplateProperty = typeof(Customer).GetProperty("OrdersTemplate", InstanceNonPublic);
        var addressesTemplateProperty = typeof(Customer).GetProperty("AddressesTemplate", InstanceNonPublic);

        Assert.NotNull(ordersTemplateProperty);
        Assert.NotNull(addressesTemplateProperty);

        var ordersTemplate = ordersTemplateProperty!.GetValue(sut) as RenderFragment<ExtendedCustomerDto>;
        var addressesTemplate = addressesTemplateProperty!.GetValue(sut) as RenderFragment<ExtendedCustomerDto>;

        Assert.NotNull(ordersTemplate);
        Assert.NotNull(addressesTemplate);

        var ordersFragment = ordersTemplate!(customer);
        var addressesFragment = addressesTemplate!(customer);

        Assert.NotNull(ordersFragment);
        Assert.NotNull(addressesFragment);
    }

    private static List<object> GetEditSections(Customer sut)
    {
        var property = typeof(Customer).GetProperty("EditSections", InstanceNonPublic);
        Assert.NotNull(property);
        var value = property!.GetValue(sut) as IEnumerable;
        Assert.NotNull(value);
        return value!.Cast<object>().ToList();
    }

    private static T? GetPrivateField<T>(object instance, string fieldName)
        where T : class
    {
        var field = instance.GetType().GetField(fieldName, InstanceNonPublic);
        Assert.NotNull(field);
        return field!.GetValue(instance) as T;
    }
}
