namespace DocumentNavi.Components.Pages.Crm.DocumentAi.Administration;

/// <summary>Admin management of prebuilt Document Intelligence models.</summary>
public partial class PrebuiltDocumentModel
{
    private bool CanManageModels => CurrentUser.IsAuthenticated && CurrentUser.HasRole("admin");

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
