using DocumentNavi.Models.Crm.Contact;

namespace RazorApp.UnitTests.DocumentNavi.Models.Crm;

/// <summary>
/// Tests for <see cref="ReadContactAddressDto"/>.
/// </summary>
public class ReadContactAddressDtoTests
{
    /// <summary>
    /// Verifies constructor argument assignment.
    /// </summary>
    [Fact]
    public void Constructor_WhenInvoked_AssignsAllProperties()
    {
        var id = Guid.NewGuid();
        var contactId = Guid.NewGuid();
        var addressTypeId = Guid.NewGuid();

        var sut = new ReadContactAddressDto(
            id,
            contactId,
            addressTypeId,
            "Billing",
            "Billing description",
            "Main Street",
            "42",
            "Suite 1",
            "12345",
            "Springfield",
            "Region",
            "Country",
            false,
            "Comment");

        Assert.Equal(id, sut.Id);
        Assert.Equal(contactId, sut.ContactId);
        Assert.Equal(addressTypeId, sut.AddressTypeId);
        Assert.Equal("Billing", sut.AddressTypeKey);
        Assert.Equal("Billing description", sut.AddressTypeDescription);
        Assert.Equal("Main Street", sut.Street);
        Assert.Equal("42", sut.HouseNumber);
        Assert.Equal("Suite 1", sut.AddressLine2);
        Assert.Equal("12345", sut.PostalCode);
        Assert.Equal("Springfield", sut.City);
        Assert.Equal("Region", sut.Region);
        Assert.Equal("Country", sut.Country);
        Assert.False(sut.IsDeleted);
        Assert.Equal("Comment", sut.Comment);
    }

    /// <summary>
    /// Verifies optional address line behavior.
    /// </summary>
    [Fact]
    public void Constructor_WhenAddressLine2IsNull_KeepsNull()
    {
        var sut = new ReadContactAddressDto(
            Guid.Empty,
            Guid.Empty,
            Guid.Empty,
            "Key",
            "Description",
            "Street",
            "1",
            null,
            "99999",
            "City",
            "Region",
            "Country",
            true,
            string.Empty);

        Assert.Null(sut.AddressLine2);
        Assert.True(sut.IsDeleted);
    }

    /// <summary>
    /// Verifies record value equality semantics.
    /// </summary>
    [Fact]
    public void Equality_WhenValuesMatch_ReturnsEqual()
    {
        var id = Guid.NewGuid();
        var contactId = Guid.NewGuid();
        var addressTypeId = Guid.NewGuid();
        var left = new ReadContactAddressDto(id, contactId, addressTypeId, "k", "d", "s", "h", null, "p", "c", "r", "co", false, "cm");
        var right = new ReadContactAddressDto(id, contactId, addressTypeId, "k", "d", "s", "h", null, "p", "c", "r", "co", false, "cm");

        Assert.Equal(left, right);
        Assert.Equal(left.GetHashCode(), right.GetHashCode());
    }
}
