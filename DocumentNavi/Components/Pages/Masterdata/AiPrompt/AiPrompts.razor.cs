using Razor.Components.GenericGrid;
using DocumentNavi.Models.Masterdata.AiPrompt;

namespace DocumentNavi.Components.Pages.Masterdata.AiPrompt;

/// <summary>Admin management of AI prompts.</summary>
public partial class AiPrompts
{
    private IReadOnlyCollection<GridDropdownFilterDefinition> DropdownFilters = [];

    private bool CanManagePrompts => CurrentUser.IsAuthenticated && CurrentUser.HasRole("admin");

    /// <summary>Refreshes localized text and user state when they change.</summary>
    protected override void OnInitialized()
    {
        LanguageService.OnChange += RefreshPage;
        CurrentUser.OnChange += RefreshPage;

        DropdownFilters =
        [
            new()
            {
                ColumnName = nameof(ReadAiPromptWithCategoryDto.CategoryDisplayName),
                ApiEndpoint = "api/AiPromptCategories",
                DisplayProperty = "DisplayName",
                ValueProperty = "Id",
                FilterKey = nameof(ReadAiPromptWithCategoryDto.CategoryId)
            }
        ];
    }

    private void RefreshPage() => _ = InvokeAsync(StateHasChanged);

    /// <summary>Detaches subscriptions when the page is closed.</summary>
    public void Dispose()
    {
        LanguageService.OnChange -= RefreshPage;
        CurrentUser.OnChange -= RefreshPage;
    }
}