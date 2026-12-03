using DocumentNavi.Models.Crm.Customer;

namespace RazorApp.UnitTests.Models.Crm;

/// <summary>
/// Unit tests for <see cref="EditCustomerAddressModel"/>.
/// </summary>
public sealed class EditCustomerAddressModelTests
{
    /// <summary>
    /// Verifies that the default constructor initializes all properties to their expected defaults.
    /// </summary>
    [Fact]
    public void Constructor_Default_InitializesPropertiesToDefaults()
    {
        var model = new EditCustomerAddressModel();

        Assert.Equal(Guid.Empty, model.Id);
        Assert.Equal(Guid.Empty, model.CustomerId);
        Assert.Equal(Guid.Empty, model.AddressTypeId);
        Assert.Equal(string.Empty, model.Street);
        Assert.Equal(string.Empty, model.HouseNumber);
        Assert.Null(model.AddressLine2);
        Assert.Equal(string.Empty, model.PostalCode);
        Assert.Equal(string.Empty, model.City);
        Assert.Equal(string.Empty, model.Region);
        Assert.Equal(string.Empty, model.Country);
    }
}
