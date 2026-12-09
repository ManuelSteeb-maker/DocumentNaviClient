namespace DocumentNavi.Components.Pages.Masterdata.AiPrompt;

/// <summary>Admin management of AI prompt categories.</summary>
public partial class AiPromptCategories
{
    private bool CanManageCategories { get; set; }

    /// <summary>Refreshes localized text and user state when they change.</summary>
    protected override async Task OnInitializedAsync()
    {
        CanManageCategories = CurrentUser.IsAuthenticated && await CurrentUser.IsInRole("admin");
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