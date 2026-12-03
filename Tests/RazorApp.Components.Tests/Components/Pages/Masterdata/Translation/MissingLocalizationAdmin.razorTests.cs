using DocumentNavi.Components.Pages.Masterdata.Translation;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Masterdata.Translation;

/// <summary>
/// Unit tests for <see cref="MissingLocalizationAdmin"/>.
/// </summary>
public class MissingLocalizationAdminRazorTests
{
    /// <summary>
    /// Exposes protected members of <see cref="MissingLocalizationAdmin"/> for testing.
    /// </summary>
    private sealed class TestableMissingLocalizationAdmin : MissingLocalizationAdmin
    {
        /// <summary>
        /// Invokes the protected <see cref="MissingLocalizationAdmin.OnInitialized"/> method.
        /// </summary>
        public void InvokeOnInitialized() => OnInitialized();
    }

    /// <summary>
    /// Verifies that <see cref="MissingLocalizationAdmin.OnInitialized"/> does not throw.
    /// </summary>
    [Fact]
    public void OnInitialized_WhenCalled_DoesNotThrow()
    {
        var sut = new TestableMissingLocalizationAdmin();

        var ex = Record.Exception(() => sut.InvokeOnInitialized());

        Assert.Null(ex);
    }

    /// <summary>
    /// Verifies that <see cref="MissingLocalizationAdmin.Dispose"/> does not throw.
    /// </summary>
    [Fact]
    public void Dispose_WhenCalled_DoesNotThrow()
    {
        var sut = new MissingLocalizationAdmin();

        var ex = Record.Exception(() => sut.Dispose());

        Assert.Null(ex);
    }

    /// <summary>
    /// Verifies that <see cref="MissingLocalizationAdmin.Dispose"/> can be safely called multiple times.
    /// </summary>
    [Fact]
    public void Dispose_CalledMultipleTimes_DoesNotThrow()
    {
        var sut = new MissingLocalizationAdmin();

        sut.Dispose();
        var ex = Record.Exception(() => sut.Dispose());

        Assert.Null(ex);
    }
}
