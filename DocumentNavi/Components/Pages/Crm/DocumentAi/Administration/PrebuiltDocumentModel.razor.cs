namespace DocumentNavi.Components.Pages.Crm.DocumentAi.Administration;

/// <summary>Admin management of prebuilt Document Intelligence models.</summary>
public partial class PrebuiltDocumentModel
{
    private bool CanManageModels { get; set; }

    /// <summary>Refreshes localized text and user state when they change.</summary>
    protected override async Task OnInitializedAsync()
    {
        CanManageModels = CurrentUser.IsAuthenticated && await CurrentUser.IsInRole("admin");
        LanguageService.OnChange += RefreshPage;
        CurrentUser.OnChange += RefreshPage;
        await base.OnInitializedAsync();
    }

    private void RefreshPage() => _ = InvokeAsync(StateHasChanged);

    /// <summary>Detaches subscriptions when the page is closed.</summary>
    public void Dispose()
    {
        LanguageService.OnChange -= RefreshPage;
        CurrentUser.OnChange -= RefreshPage;
    }
}
