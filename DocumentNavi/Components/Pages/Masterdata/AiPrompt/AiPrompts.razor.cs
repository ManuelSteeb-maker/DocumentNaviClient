using Razor.Components.GenericGrid;
using DocumentNavi.Models.Masterdata.AiPrompt;

namespace DocumentNavi.Components.Pages.Masterdata.AiPrompt;

/// <summary>Admin management of AI prompts.</summary>
public partial class AiPrompts
{
    private IReadOnlyCollection<GridDropdownFilterDefinition> DropdownFilters = [];

    private bool CanManagePrompts { get; set; }

    /// <summary>Refreshes localized text and user state when they change.</summary>
    protected override async Task OnInitializedAsync()
    {
        LanguageService.OnChange += RefreshPage;
        CurrentUser.OnChange += RefreshPage;

        CanManagePrompts = CurrentUser.IsAuthenticated && await CurrentUser.IsInRole("admin");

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