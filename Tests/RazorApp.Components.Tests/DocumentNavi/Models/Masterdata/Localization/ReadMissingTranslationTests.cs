using DocumentNavi.Models.Masterdata.Localization;

namespace RazorApp.Components.Tests.DocumentNavi.Models.Masterdata.Localization;

/// <summary>
/// Tests for missing translation types.
/// </summary>
public class ReadMissingTranslationTests
{
    /// <summary>
    /// Verifies mutable property assignment.
    /// </summary>
    [Fact]
    public void ReadMissingTranslation_AssignsProperties()
    {
        var id = Guid.NewGuid();
        var sut = new ReadMissingTranslation
        {
            Id = id,
            Key = "A.B",
            TenantId = "tenant",
            Culture = "de-DE",
            Comment = "c",
            State = EntityState.Active | EntityState.Pending,
        };

        Assert.Equal(id, sut.Id);
        Assert.Equal("A.B", sut.Key);
        Assert.Equal(EntityState.Active | EntityState.Pending, sut.State);
    }

    /// <summary>
    /// Verifies enum values.
    /// </summary>
    [Theory]
    [InlineData(EntityState.New, 1)]
    [InlineData(EntityState.Modified, 2)]
    [InlineData(EntityState.Deleted, 4)]
    [InlineData(EntityState.Archived, 8)]
    [InlineData(EntityState.Pending, 16)]
    [InlineData(EntityState.Active, 32)]
    public void EntityState_HasExpectedValues(EntityState state, int expected)
    {
        Assert.Equal(expected, (int)state);
    }

    /// <summary>
    /// Verifies record assignment for translation suggestion.
    /// </summary>
    [Fact]
    public void ReadTranslationSuggestionDto_AssignsProperties()
    {
        var id = Guid.NewGuid();
        var sut = new ReadTranslationSuggestionDto(id, "K", "V", "en-US", null, 1, null);

        Assert.Equal(id, sut.Id);
        Assert.Null(sut.TenantId);
        Assert.Null(sut.Comment);
    }
}
