using DocumentNavi.Models.Crm.Customer;

namespace RazorApp.UnitTests.DocumentNavi.Models.Crm;

/// <summary>
/// Tests for <see cref="ExtendedCustomerDto"/>.
/// </summary>
public class ExtendedCustomerDtoTests
{
    /// <summary>
    /// Verifies that constructor arguments are assigned to properties.
    /// </summary>
    [Fact]
    public void Constructor_WhenInvoked_AssignsAllProperties()
    {
        var id = Guid.NewGuid();
        var sut = new ExtendedCustomerDto(
            id,
            100,
            "Mr",
            "Doe",
            "John",
            "Acme",
            "Preferred",
            "Cash",
            500.5m,
            true);

        Assert.Equal(id, sut.Id);
        Assert.Equal(100, sut.CustomerNumber);
        Assert.Equal("Mr", sut.Title);
        Assert.Equal("Doe", sut.FamilyName);
        Assert.Equal("John", sut.GivenName);
        Assert.Equal("Acme", sut.CompanyName);
        Assert.Equal("Preferred", sut.Description);
        Assert.Equal("Cash", sut.Key);
        Assert.Equal(500.5m, sut.LimitValue);
        Assert.True(sut.IsActive);
    }

    /// <summary>
    /// Verifies that nullable fields accept null values.
    /// </summary>
    [Fact]
    public void Constructor_WhenNullableArgumentsAreNull_StoresNullValues()
    {
        var sut = new ExtendedCustomerDto(
            null,
            0,
            string.Empty,
            null,
            string.Empty,
            string.Empty,
            null,
            null,
            null,
            false);

        Assert.Null(sut.Id);
        Assert.Null(sut.FamilyName);
        Assert.Null(sut.Description);
        Assert.Null(sut.Key);
        Assert.Null(sut.LimitValue);
        Assert.False(sut.IsActive);
    }

    /// <summary>
    /// Verifies record value equality semantics.
    /// </summary>
    [Fact]
    public void Equality_WhenValuesMatch_ReturnsEqual()
    {
        var id = Guid.NewGuid();
        var left = new ExtendedCustomerDto(id, 1, "T", "F", "G", "C", "D", "K", 1m, true);
        var right = new ExtendedCustomerDto(id, 1, "T", "F", "G", "C", "D", "K", 1m, true);

        Assert.Equal(left, right);
        Assert.Equal(left.GetHashCode(), right.GetHashCode());
    }
}
