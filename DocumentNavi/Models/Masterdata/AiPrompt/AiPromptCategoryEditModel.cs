using Razor.Components.Common;
using Razor.Components.GenericEdit;
using System.ComponentModel.DataAnnotations;

namespace DocumentNavi.Models.Masterdata.AiPrompt;

/// <summary>Editable AI prompt category model used by CRUD pages.</summary>
public sealed class AiPromptCategoryEditModel : EditModelBase, IHasId<Guid>
{
    /// <summary>Identifier of the category when editing an existing item.</summary>
    [GridEdit(Visible = false)]
    public Guid Id { get; set; }

    /// <summary>Unique category key.</summary>
    [Required, StringLength(100)]
    [GridEdit(DisplayName = "AiPromptCategory.Key", Required = true)]
    public string Key { get; set; } = string.Empty;

    /// <summary>Display name shown to users.</summary>
    [Required, StringLength(200)]
    [GridEdit(DisplayName = "AiPromptCategory.DisplayName", Required = true)]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Optional category description.</summary>
    [StringLength(2000)]
    [GridEdit(DisplayName = "AiPromptCategory.Description", Size = EditFieldSize.Large)]
    public string? Description { get; set; }

    /// <summary>Sort order used in the UI.</summary>
    [GridEdit(DisplayName = "AiPromptCategory.SortOrder")]
    public int SortOrder { get; set; }

    /// <summary>Indicates whether the category is active.</summary>
    [GridEdit(DisplayName = "AiPromptCategory.IsActive")]
    public bool IsActive { get; set; } = true;

    /// <summary>Optional category comment.</summary>
    [StringLength(2000)]
    [GridEdit(DisplayName = "AiPromptCategory.Comment", Size = EditFieldSize.Large)]
    public string? Comment { get; set; }
}