using Razor.Components.Common;
using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Masterdata.AiPrompt;

/// <summary>Represents an AI prompt row returned by the CQRS grid endpoint, including category metadata.</summary>
public sealed class ReadAiPromptWithCategoryDto : IHasId<Guid>
{
    /// <summary>Unique identifier of the prompt.</summary>
    [GridColumn(Visible = false)]
    public Guid Id { get; set; }

    /// <summary>Unique prompt key.</summary>
    [GridColumn(DisplayName = "AiPrompt.Key")]
    public string Key { get; set; } = string.Empty;

    /// <summary>Prompt content sent to the AI model.</summary>
    [GridColumn(DisplayName = "AiPrompt.Prompt")]
    public string Prompt { get; set; } = string.Empty;

    /// <summary>Identifier of the associated prompt category.</summary>
    [GridColumn(Visible = false)]
    public Guid AiPromptCategoryId { get; set; }

    /// <summary>Category identifier alias used by the grid filter contract.</summary>
    [GridColumn(Visible = false)]
    public Guid CategoryId => AiPromptCategoryId;

    /// <summary>Category key alias projected by the CQRS endpoint.</summary>
    [GridColumn(DisplayName = "AiPrompt.CategoryKey")]
    public string CategoryKey { get; set; } = string.Empty;

    /// <summary>Category display name alias projected by the CQRS endpoint.</summary>
    [GridColumn(DisplayName = "AiPrompt.CategoryDisplayName")]
    public string CategoryDisplayName { get; set; } = string.Empty;

    /// <summary>Indicates whether the linked category is active.</summary>
    [GridColumn(DisplayName = "AiPrompt.CategoryIsActive")]
    public bool CategoryIsActive { get; set; }

    /// <summary>Optional prompt comment.</summary>
    [GridColumn(DisplayName = "AiPrompt.Comment")]
    public string? Comment { get; set; }
}
