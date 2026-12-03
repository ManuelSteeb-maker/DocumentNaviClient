using DocumentNavi.Models.Crm.Customer;

namespace RazorApp.Components.Tests.Models.Crm;

/// <summary>
/// Unit tests for <see cref="CustomerEditModel"/>.
/// </summary>
public class CustomerEditModelTests
{
    /// <summary>
    /// Verifies ToString formatting with all properties set.
    /// </summary>
    [Fact]
    public void ToString_AllPropertiesSet_ReturnsFormattedString()
    {
        var model = new CustomerEditModel
        {
            CustomerNumber = 42,
            FamilyName = "Doe",
            GivenName = "John",
            Title = "Mr",
        };

        var result = model.ToString();

        Assert.Equal("42Doe John (Mr)", result);
    }

    /// <summary>
    /// Verifies ToString when all nullable properties are null.
    /// </summary>
    [Fact]
    public void ToString_AllNull_ReturnsFormattedStringWithEmptyParts()
    {
        var model = new CustomerEditModel();

        var result = model.ToString();

        Assert.Equal("  ()", result);
    }

    /// <summary>
    /// Verifies ToString with only a customer number set.
    /// </summary>
    [Fact]
    public void ToString_OnlyCustomerNumber_ReturnsExpectedString()
    {
        var model = new CustomerEditModel { CustomerNumber = 7 };

        var result = model.ToString();

        Assert.Equal("7  ()", result);
    }
}
