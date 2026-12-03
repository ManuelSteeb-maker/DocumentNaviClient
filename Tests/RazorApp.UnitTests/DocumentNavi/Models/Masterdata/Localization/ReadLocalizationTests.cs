using DocumentNavi.Models.Masterdata.Localization;

namespace RazorApp.UnitTests.DocumentNavi.Models.Masterdata.Localization;

/// <summary>
/// Tests for <see cref="ReadLocalization"/>.
/// </summary>
public class ReadLocalizationTests
{
    /// <summary>
    /// Verifies constructor argument assignment.
    /// </summary>
    [Fact]
    public void Constructor_WhenInvoked_AssignsAllProperties()
    {
        var id = Guid.NewGuid();
        var sut = new ReadLocalization(id, "Key", "Value", "en-US", 2, "tenant", "comment");

        Assert.Equal(id, sut.Id);
        Assert.Equal("Key", sut.Key);
        Assert.Equal("Value", sut.Value);
        Assert.Equal("en-US", sut.Culture);
        Assert.Equal(2, sut.Version);
        Assert.Equal("tenant", sut.TenantId);
        Assert.Equal("comment", sut.Comment);
    }

    /// <summary>
    /// Verifies nullable tenant id support.
    /// </summary>
    [Fact]
    public void Constructor_WhenTenantIdIsNull_KeepsNull()
    {
        var sut = new ReadLocalization(Guid.Empty, "K", "V", "de-DE", 1, null, string.Empty);

        Assert.Null(sut.TenantId);
    }

    /// <summary>
    /// Verifies record value equality semantics.
    /// </summary>
    [Fact]
    public void Equality_WhenValuesMatch_ReturnsEqual()
    {
        var id = Guid.NewGuid();
        var left = new ReadLocalization(id, "k", "v", "c", 1, "t", "cm");
        var right = new ReadLocalization(id, "k", "v", "c", 1, "t", "cm");

        Assert.Equal(left, right);
        Assert.Equal(left.GetHashCode(), right.GetHashCode());
    }

    /// <summary>
    /// Verifies the value column can be edited inline.
    /// </summary>
    [Fact]
    public void ValueColumn_IsEditable()
    {
        var parameter = typeof(ReadLocalization).GetConstructors()
            .Single()
            .GetParameters()
            .Single(parameter => parameter.Name == nameof(ReadLocalization.Value));
        var column = parameter.GetCustomAttributes(typeof(Razor.Components.GenericGrid.GridColumnAttribute), false)
            .Cast<Razor.Components.GenericGrid.GridColumnAttribute>()
            .SingleOrDefault();

        Assert.NotNull(column);
        Assert.True(column.Editable);
    }
}
