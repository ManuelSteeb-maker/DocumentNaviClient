using DocumentNavi.Models.Masterdata.Localization;

namespace RazorApp.UnitTests.DocumentNavi.Models.Masterdata.Localization;

/// <summary>
/// Tests for <see cref="ReadMissingTranslation"/>, <see cref="EntityState"/>, and <see cref="ReadTranslationSuggestionDto"/>.
/// </summary>
public class ReadMissingTranslationTests
{
    /// <summary>
    /// Verifies default values.
    /// </summary>
    [Fact]
    public void Constructor_WhenInvoked_SetsExpectedDefaults()
    {
        var sut = new ReadMissingTranslation();

        Assert.Equal(Guid.Empty, sut.Id);
        Assert.Null(sut.TenantId);
        Assert.Null(sut.Comment);
        Assert.Equal(default, sut.State);
    }

    /// <summary>
    /// Verifies property round-tripping.
    /// </summary>
    [Fact]
    public void Properties_WhenAssigned_KeepValues()
    {
        var id = Guid.NewGuid();
        var sut = new ReadMissingTranslation
        {
            Id = id,
            Key = "Crm.Key",
            TenantId = "tenant",
            Culture = "de-DE",
            Comment = "missing",
            State = EntityState.New | EntityState.Pending,
        };

        Assert.Equal(id, sut.Id);
        Assert.Equal("Crm.Key", sut.Key);
        Assert.Equal("tenant", sut.TenantId);
        Assert.Equal("de-DE", sut.Culture);
        Assert.Equal("missing", sut.Comment);
        Assert.Equal(EntityState.New | EntityState.Pending, sut.State);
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
    public void EntityState_WhenRead_ExposesExpectedNumericValues(EntityState state, int expected)
    {
        Assert.Equal(expected, (int)state);
    }

    /// <summary>
    /// Verifies [Flags] semantics.
    /// </summary>
    [Fact]
    public void EntityState_WhenCombined_SupportsFlagChecks()
    {
        var combined = EntityState.New | EntityState.Modified | EntityState.Active;

        Assert.True(combined.HasFlag(EntityState.New));
        Assert.True(combined.HasFlag(EntityState.Modified));
        Assert.True(combined.HasFlag(EntityState.Active));
        Assert.False(combined.HasFlag(EntityState.Deleted));
    }

    /// <summary>
    /// Verifies constructor assignment for suggestion DTO.
    /// </summary>
    [Fact]
    public void ReadTranslationSuggestionDto_WhenConstructed_AssignsAllProperties()
    {
        var id = Guid.NewGuid();
        var sut = new ReadTranslationSuggestionDto(id, "Key", "Value", "en-US", "tenant", 3, "comment");

        Assert.Equal(id, sut.Id);
        Assert.Equal("Key", sut.Key);
        Assert.Equal("Value", sut.Value);
        Assert.Equal("en-US", sut.Culture);
        Assert.Equal("tenant", sut.TenantId);
        Assert.Equal(3, sut.Version);
        Assert.Equal("comment", sut.Comment);
    }

    /// <summary>
    /// Verifies nullable fields for suggestion DTO.
    /// </summary>
    [Fact]
    public void ReadTranslationSuggestionDto_WhenNullableFieldsAreNull_KeepsNull()
    {
        var sut = new ReadTranslationSuggestionDto(Guid.Empty, "K", "V", "de-DE", null, 1, null);

        Assert.Null(sut.TenantId);
        Assert.Null(sut.Comment);
    }
}
