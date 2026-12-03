using Microsoft.AspNetCore.Components;
using Razor.Components.Common;
using Razor.Services;

namespace DocumentNavi.Components.Pages.Masterdata.Translation;

/// <summary>
/// Blazor component for displaying and managing localization master data.
/// Provides the user interface for viewing and interacting with localization master data.
/// </summary>
public partial class LocalizationAdmin : Base, IDisposable
{
    /// <summary>
    /// Gets or sets the language service for localization support.
    /// </summary>
    [Inject] private LanguageService Lang { get; set; } = default!;

    /// <summary>
    /// Called when the component is first initialized.
    /// </summary>
    protected override void OnInitialized()
    {
        // initialization logic here
    }

    /// <summary>
    /// Disposes of resources used by the component.
    /// </summary>
    public void Dispose()
    {
        // cleanup logic here
        GC.SuppressFinalize(this);
    }
}
