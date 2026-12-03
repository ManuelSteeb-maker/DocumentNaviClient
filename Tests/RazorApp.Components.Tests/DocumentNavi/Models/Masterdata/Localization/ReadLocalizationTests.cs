using DocumentNavi.Models.Masterdata.Localization;

namespace RazorApp.Components.Tests.DocumentNavi.Models.Masterdata.Localization;

/// <summary>
/// Tests for <see cref="ReadLocalization"/>.
/// </summary>
public class ReadLocalizationTests
{
    /// <summary>
    /// Verifies constructor assignment.
    /// </summary>
    [Fact]
    public void Constructor_AssignsProperties()
    {
        var id = Guid.NewGuid();
        var sut = new ReadLocalization(id, "Key", "Value", "en-US", 1, null, "Comment");

        Assert.Equal(id, sut.Id);
        Assert.Equal("Key", sut.Key);
        Assert.Equal("Value", sut.Value);
        Assert.Equal("en-US", sut.Culture);
        Assert.Null(sut.TenantId);
    }

    /// <summary>
    /// Verifies record value equality.
    /// </summary>
    [Fact]
    public void Equality_ForSameValues_ReturnsTrue()
    {
        var id = Guid.NewGuid();
        var left = new ReadLocalization(id, "K", "V", "de-DE", 2, "T", "C");
        var right = new ReadLocalization(id, "K", "V", "de-DE", 2, "T", "C");

        Assert.Equal(left, right);
    }
}
