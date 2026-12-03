using Razor.Components.Common;
using Razor.Components.GenericEdit;
using System.ComponentModel.DataAnnotations;

namespace DocumentNavi.Models.Masterdata.AiPrompt;

/// <summary>Editable AI prompt model used by CRUD pages.</summary>
public sealed class AiPromptEditModel : EditModelBase, IHasId<Guid>
{
    /// <summary>Identifier of the prompt when editing an existing item.</summary>
    [GridEdit(Visible = false)]
    public Guid Id { get; set; }

    /// <summary>Unique prompt key.</summary>
    [Required, StringLength(200)]
    [GridEdit(DisplayName = "AiPrompt.Key", Required = true)]
    public string Key { get; set; } = string.Empty;

    /// <summary>Prompt text content.</summary>
    [Required, StringLength(8000)]
    [GridEdit(DisplayName = "AiPrompt.Prompt", Required = true, Size = EditFieldSize.Large)]
    public string Prompt { get; set; } = string.Empty;

    /// <summary>Category to which this prompt belongs.</summary>
    [GridEdit(
        DisplayName = "AiPrompt.Category",
        Required = true,
        ReferenceDataEndpoint = "api/AiPromptCategories",
        ReferenceDataDisplayProperty = "displayName",
        ReferenceDataValueProperty = "id",
        ReferenceDataInactiveProperty = "isActive")]
    public Guid AiPromptCategoryId { get; set; }

    /// <summary>Optional prompt comment.</summary>
    [StringLength(2000)]
    [GridEdit(DisplayName = "AiPrompt.Comment", Size = EditFieldSize.Large)]
    public string? Comment { get; set; }
}