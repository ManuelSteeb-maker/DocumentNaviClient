namespace DocumentNavi.Components.Pages.Masterdata.AiPrompt;

/// <summary>Admin management of AI prompt categories.</summary>
public partial class AiPromptCategories
{
    private bool CanManageCategories => CurrentUser.IsAuthenticated && CurrentUser.HasRole("admin");

    /// <summary>Refreshes localized text and user state when they change.</summary>
    protected override void OnInitialized()
    {
        LanguageService.OnChange += RefreshPage;
        CurrentUser.OnChange += RefreshPage;
    }

    private void RefreshPage() => _ = InvokeAsync(StateHasChanged);

    /// <summary>Detaches subscriptions when the page is closed.</summary>
    public void Dispose()
    {
        LanguageService.OnChange -= RefreshPage;
        CurrentUser.OnChange -= RefreshPage;
    }
}