using DocumentNavi.Components.Pages.Masterdata.Translation;

namespace RazorApp.UnitTests.Components.Pages.Masterdata.Translation;

/// <summary>
/// Unit tests for <see cref="LocalizationAdmin"/> lifecycle methods.
/// </summary>
public class LocalizationAdminRazorTests
{
    /// <summary>
    /// Verifies that <c>OnInitialized</c> completes without throwing.
    /// </summary>
    [Fact]
    public void OnInitialized_WhenInvoked_DoesNotThrow()
    {
        // Arrange
        var sut = new TestableLocalizationAdmin();

        // Act
        var exception = Record.Exception(() => sut.InvokeOnInitialized());

        // Assert
        Assert.Null(exception);
    }

    /// <summary>
    /// Verifies that <c>Dispose</c> completes without throwing.
    /// </summary>
    [Fact]
    public void Dispose_WhenInvoked_DoesNotThrow()
    {
        // Arrange
        var sut = new LocalizationAdmin();

        // Act
        var exception = Record.Exception(() => sut.Dispose());

        // Assert
        Assert.Null(exception);
    }

    /// <summary>
    /// Verifies that <c>Dispose</c> can be invoked multiple times safely.
    /// </summary>
    [Fact]
    public void Dispose_WhenCalledMultipleTimes_DoesNotThrow()
    {
        // Arrange
        var sut = new LocalizationAdmin();

        // Act
        sut.Dispose();
        var exception = Record.Exception(() => sut.Dispose());

        // Assert
        Assert.Null(exception);
    }

    /// <summary>
    /// Test-only subclass exposing the protected <c>OnInitialized</c> lifecycle method.
    /// </summary>
    private sealed class TestableLocalizationAdmin : LocalizationAdmin
    {
        /// <summary>
        /// Invokes the protected <c>OnInitialized</c> method for testing.
        /// </summary>
        public void InvokeOnInitialized() => OnInitialized();
    }
}
