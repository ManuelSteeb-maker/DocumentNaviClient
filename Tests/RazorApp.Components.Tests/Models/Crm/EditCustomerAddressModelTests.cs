using DocumentNavi.Models.Crm.Contact;

namespace RazorApp.Components.Tests.Models.Crm;

/// <summary>
/// Unit tests for <see cref="EditContactAddressModel"/>.
/// </summary>
public sealed class EditContactAddressModelTests
{
    /// <summary>
    /// Verifies that the default constructor initializes all string properties to
    /// <see cref="string.Empty"/>, nullable strings to <see langword="null"/>, and
    /// <see cref="Guid"/> properties to <see cref="Guid.Empty"/>.
    /// </summary>
    [Fact]
    public void Constructor_Default_InitializesPropertiesWithDefaults()
    {
        // Arrange & Act
        var model = new EditContactAddressModel();

        // Assert
        Assert.Equal(Guid.Empty, model.Id);
        Assert.Equal(Guid.Empty, model.ContactId);
        Assert.Equal(Guid.Empty, model.AddressTypeId);
        Assert.Equal(string.Empty, model.Street);
        Assert.Equal(string.Empty, model.HouseNumber);
        Assert.Null(model.AddressLine2);
        Assert.Equal(string.Empty, model.PostalCode);
        Assert.Equal(string.Empty, model.City);
        Assert.Equal(string.Empty, model.Region);
        Assert.Equal(string.Empty, model.Country);
    }

    /// <summary>
    /// Verifies that the default constructor produces a non-null instance assignable to its base type and interface.
    /// </summary>
    [Fact]
    public void Constructor_Default_ReturnsInstanceAssignableToBaseAndInterface()
    {
        // Arrange & Act
        var model = new EditContactAddressModel();

        // Assert
        Assert.NotNull(model);
        Assert.IsAssignableFrom<Razor.Components.Common.IHasId<Guid>>(model);
    }

    /// <summary>
    /// Verifies that two independently constructed instances are distinct reference-equal objects with equal default state.
    /// </summary>
    [Fact]
    public void Constructor_Default_CreatesIndependentInstances()
    {
        // Arrange & Act
        var first = new EditContactAddressModel();
        var second = new EditContactAddressModel();

        // Assert
        Assert.NotSame(first, second);
        Assert.Equal(first.Id, second.Id);
        Assert.Equal(first.Street, second.Street);
    }
}
