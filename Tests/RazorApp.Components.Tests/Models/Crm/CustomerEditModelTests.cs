using DocumentNavi.Models.Crm.Contact;

namespace RazorApp.Components.Tests.Models.Crm;

/// <summary>
/// Unit tests for <see cref="ContactEditModel"/>.
/// </summary>
public class ContactEditModelTests
{
    /// <summary>
    /// Verifies ToString formatting with all properties set.
    /// </summary>
    [Fact]
    public void ToString_AllPropertiesSet_ReturnsFormattedString()
    {
        var model = new ContactEditModel
        {
            ContactNumber = 42,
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
        var model = new ContactEditModel();

        var result = model.ToString();

        Assert.Equal("  ()", result);
    }

    /// <summary>
    /// Verifies ToString with only a contact number set.
    /// </summary>
    [Fact]
    public void ToString_OnlyContactNumber_ReturnsExpectedString()
    {
        var model = new ContactEditModel { ContactNumber = 7 };

        var result = model.ToString();

        Assert.Equal("7  ()", result);
    }
}
