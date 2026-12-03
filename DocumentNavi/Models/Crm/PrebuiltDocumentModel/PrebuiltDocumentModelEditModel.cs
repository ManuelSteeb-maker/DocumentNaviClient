using Razor.Components.Common;
using Razor.Components.GenericEdit;
using System.ComponentModel.DataAnnotations;

namespace DocumentNavi.Models.Crm;

/// <summary>Editable prebuilt Document Intelligence model, mirrors the backend Create and Update DTOs.</summary>
public sealed class PrebuiltDocumentModelEditModel : EditModelBase, IHasId<Guid>
{
    /// <summary>Identifier of an already persisted model entry.</summary>
    [GridEdit(Visible = false)]
    public Guid Id { get; set; }

    /// <summary>Document Intelligence model identifier, required and limited to 100 characters.</summary>
    [Required, StringLength(100)]
    [GridEdit(DisplayName = "PrebuiltDocumentModel.ModelId", Required = true)]
    public string ModelId { get; set; } = string.Empty;

    /// <summary>Optional description, limited to 2,000 characters.</summary>
    [StringLength(2000)]
    [GridEdit(DisplayName = "PrebuiltDocumentModel.Description", Size = EditFieldSize.Large)]
    public string? Description { get; set; }

    /// <summary>Whether the model can be selected for classification and analysis.</summary>
    [GridEdit(DisplayName = "PrebuiltDocumentModel.IsActive")]
    public bool IsActive { get; set; } = true;
}
