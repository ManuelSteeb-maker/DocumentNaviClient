using DocumentNavi.Components.Pages.Masterdata.Translation;

namespace RazorApp.UnitTests.Components.Pages.Masterdata.Translation;

/// <summary>
/// Unit tests for <see cref="MissingLocalizationAdmin"/>.
/// </summary>
public class MissingLocalizationAdminRazorTests
{
    /// <summary>
    /// Test double exposing protected members of <see cref="MissingLocalizationAdmin"/>.
    /// </summary>
    private sealed class TestableMissingLocalizationAdmin : MissingLocalizationAdmin
    {
        /// <summary>
        /// Invokes the protected OnInitialized method.
        /// </summary>
        public void InvokeOnInitialized() => OnInitialized();
    }

    /// <summary>
    /// Verifies that OnInitialized runs without throwing.
    /// </summary>
    [Fact]
    public void OnInitialized_WhenInvoked_DoesNotThrow()
    {
        // Arrange
        var sut = new TestableMissingLocalizationAdmin();

        // Act
        var ex = Record.Exception(() => sut.InvokeOnInitialized());

        // Assert
        Assert.Null(ex);
    }

    /// <summary>
    /// Verifies that Dispose runs without throwing.
    /// </summary>
    [Fact]
    public void Dispose_WhenInvoked_DoesNotThrow()
    {
        // Arrange
        var sut = new MissingLocalizationAdmin();

        // Act
        var ex = Record.Exception(() => sut.Dispose());

        // Assert
        Assert.Null(ex);
    }

    /// <summary>
    /// Verifies that Dispose can be called multiple times without throwing.
    /// </summary>
    [Fact]
    public void Dispose_WhenCalledMultipleTimes_DoesNotThrow()
    {
        // Arrange
        var sut = new MissingLocalizationAdmin();

        // Act
        sut.Dispose();
        var ex = Record.Exception(() => sut.Dispose());

        // Assert
        Assert.Null(ex);
    }
}
