using DocumentNavi.Models.Crm.Contact;

namespace RazorApp.UnitTests.DocumentNavi.Models.Crm;

/// <summary>
/// Tests for <see cref="ReadContactDto"/>.
/// </summary>
public class ExtendedContactDtoTests
{
    /// <summary>
    /// Verifies that constructor arguments are assigned to properties.
    /// </summary>
    [Fact]
    public void Constructor_WhenInvoked_AssignsAllProperties()
    {
        var id = Guid.NewGuid();
        var sut = new ReadContactDto(
            id,
            100,
            "Mr",
            "Doe",
            "John",
            "Acme",
            "Preferred",
            true);

        Assert.Equal(id, sut.Id);
        Assert.Equal(100, sut.ContactNumber);
        Assert.Equal("Mr", sut.Title);
        Assert.Equal("Doe", sut.FamilyName);
        Assert.Equal("John", sut.GivenName);
        Assert.Equal("Acme", sut.CompanyName);
        Assert.Equal("Preferred", sut.Description);
        Assert.True(sut.IsActive);
    }

    /// <summary>
    /// Verifies that nullable fields accept null values.
    /// </summary>
    [Fact]
    public void Constructor_WhenNullableArgumentsAreNull_StoresNullValues()
    {
        var sut = new ReadContactDto(
            null,
            0,
            string.Empty,
            null,
            string.Empty,
            string.Empty,
            null,
            false);

        Assert.Null(sut.Id);
        Assert.Null(sut.FamilyName);
        Assert.Null(sut.Description);
        Assert.False(sut.IsActive);
    }

    /// <summary>
    /// Verifies record value equality semantics.
    /// </summary>
    [Fact]
    public void Equality_WhenValuesMatch_ReturnsEqual()
    {
        var id = Guid.NewGuid();
        var left = new ReadContactDto(id, 1, "T", "F", "G", "C", "D", true);
        var right = new ReadContactDto(id, 1, "T", "F", "G", "C", "D", true);

        Assert.Equal(left, right);
        Assert.Equal(left.GetHashCode(), right.GetHashCode());
    }
}
