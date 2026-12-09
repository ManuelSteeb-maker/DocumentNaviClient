using DocumentNavi.Models.Crm.Contact;

namespace RazorApp.Components.Tests.DocumentNavi.Models.Crm;

/// <summary>
/// Tests for <see cref="ReadContactAddressDto"/>.
/// </summary>
public class ReadContactAddressDtoTests
{
    /// <summary>
    /// Verifies constructor assignment.
    /// </summary>
    [Fact]
    public void Constructor_AssignsAllProperties()
    {
        var id = Guid.NewGuid();
        var contactId = Guid.NewGuid();
        var addressTypeId = Guid.NewGuid();

        var sut = new ReadContactAddressDto(id, contactId, addressTypeId, "Billing", "Billing desc", "Street", "1", null, "12345", "City", "Region", "Country", false, "comment");

        Assert.Equal(id, sut.Id);
        Assert.Equal(contactId, sut.ContactId);
        Assert.Equal(addressTypeId, sut.AddressTypeId);
        Assert.Null(sut.AddressLine2);
        Assert.Equal("comment", sut.Comment);
    }

    /// <summary>
    /// Verifies record value equality.
    /// </summary>
    [Fact]
    public void Equality_ForSameValues_ReturnsTrue()
    {
        var id = Guid.NewGuid();
        var contactId = Guid.NewGuid();
        var addressTypeId = Guid.NewGuid();

        var left = new ReadContactAddressDto(id, contactId, addressTypeId, "k", "d", "s", "h", null, "p", "c", "r", "co", false, "cm");
        var right = new ReadContactAddressDto(id, contactId, addressTypeId, "k", "d", "s", "h", null, "p", "c", "r", "co", false, "cm");

        Assert.Equal(left, right);
    }
}
