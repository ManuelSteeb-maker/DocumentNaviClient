using Razor.Components.Common;
using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Masterdata.AiPrompt;

/// <summary>Represents an AI prompt category returned from read endpoints.</summary>
public sealed class ReadAiPromptCategoryDto : IHasId<Guid>
{
    /// <summary>Unique identifier of the prompt category.</summary>
    [GridColumn(Visible = false)]
    public Guid Id { get; set; }

    /// <summary>Unique category key.</summary>
    [GridColumn(DisplayName = "AiPromptCategory.Key")]
    public string Key { get; set; } = string.Empty;

    /// <summary>Display name shown to users.</summary>
    [GridColumn(DisplayName = "AiPromptCategory.DisplayName")]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Optional category description.</summary>
    [GridColumn(DisplayName = "AiPromptCategory.Description")]
    public string? Description { get; set; }

    /// <summary>Sort order used to arrange categories.</summary>
    [GridColumn(DisplayName = "AiPromptCategory.SortOrder")]
    public int SortOrder { get; set; }

    /// <summary>Indicates whether this category is active.</summary>
    [GridColumn(DisplayName = "AiPromptCategory.IsActive")]
    public bool IsActive { get; set; }

    /// <summary>Optional category comment.</summary>
    [GridColumn(DisplayName = "AiPromptCategory.Comment")]
    public string? Comment { get; set; }
}