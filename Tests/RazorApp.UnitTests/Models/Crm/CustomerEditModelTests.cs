using DocumentNavi.Models.Crm.Customer;

namespace RazorApp.UnitTests.Models.Crm;

/// <summary>
/// Unit tests for <see cref="CustomerEditModel.ToString"/>.
/// </summary>
public class CustomerEditModelTests
{
    /// <summary>
    /// Verifies ToString concatenates all fields correctly when populated.
    /// </summary>
    [Fact]
    public void ToString_AllFieldsPopulated_ReturnsConcatenatedString()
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
    /// Verifies ToString handles all null/default string values.
    /// </summary>
    [Fact]
    public void ToString_AllStringsNull_ReturnsFormattedWithEmpties()
    {
        var model = new CustomerEditModel();

        var result = model.ToString();

        Assert.Equal("  ()", result);
    }
}
