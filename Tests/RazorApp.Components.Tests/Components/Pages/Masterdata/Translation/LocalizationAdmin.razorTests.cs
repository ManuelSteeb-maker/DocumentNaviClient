using DocumentNavi.Components.Pages.Masterdata.Translation;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Masterdata.Translation;

/// <summary>
/// Unit tests for <see cref="LocalizationAdmin"/>.
/// </summary>
public class LocalizationAdminRazorTests
{
    /// <summary>
    /// Exposes protected members of <see cref="LocalizationAdmin"/> for testing.
    /// </summary>
    private sealed class TestableLocalizationAdmin : LocalizationAdmin
    {
        /// <summary>
        /// Invokes the protected <see cref="LocalizationAdmin.OnInitialized"/> method.
        /// </summary>
        public void InvokeOnInitialized() => OnInitialized();
    }

    /// <summary>
    /// Verifies that <see cref="LocalizationAdmin.OnInitialized"/> does not throw.
    /// </summary>
    [Fact]
    public void OnInitialized_WhenCalled_DoesNotThrow()
    {
        var sut = new TestableLocalizationAdmin();

        var ex = Record.Exception(() => sut.InvokeOnInitialized());

        Assert.Null(ex);
    }

    /// <summary>
    /// Verifies that <see cref="LocalizationAdmin.Dispose"/> does not throw.
    /// </summary>
    [Fact]
    public void Dispose_WhenCalled_DoesNotThrow()
    {
        var sut = new LocalizationAdmin();

        var ex = Record.Exception(() => sut.Dispose());

        Assert.Null(ex);
    }

    /// <summary>
    /// Verifies that <see cref="LocalizationAdmin.Dispose"/> can be safely called multiple times.
    /// </summary>
    [Fact]
    public void Dispose_CalledMultipleTimes_DoesNotThrow()
    {
        var sut = new LocalizationAdmin();

        sut.Dispose();
        var ex = Record.Exception(() => sut.Dispose());

        Assert.Null(ex);
    }
}
