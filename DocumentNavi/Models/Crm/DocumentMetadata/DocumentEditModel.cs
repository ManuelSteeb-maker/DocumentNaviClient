using Razor.Components.Common;
using Razor.Components.GenericEdit;
using System.ComponentModel.DataAnnotations;

namespace DocumentNavi.Models.Crm;

/// <summary>Only user-owned metadata is submitted by the generic edit form.</summary>
public sealed class DocumentEditModel : EditModelBase, IHasId<Guid>
{
    /// <summary>Identifier of an already persisted document.</summary>
    [GridEdit(Visible = false)]
    public Guid Id { get; set; }

    /// <summary>Required title, limited to 200 characters.</summary>
    [Required, StringLength(200)]
    [GridEdit(DisplayName = "Documents.Title", Required = true)]
    public string Title { get; set; } = "";

    /// <summary>Document bytes used by the viewer; loaded on demand from the content endpoint.</summary>
    [GridEdit(IsImage = true, DisplayName = "Documents.Preview", Size = EditFieldSize.Large, AllowDelete = false, AllowUpload = false)]
    public byte[]? Data { get; init; }

    /// <summary>Optional description, limited to 2,000 characters.</summary>
    [StringLength(2000)]
    [GridEdit(DisplayName = "Documents.Description", Size = EditFieldSize.Large)]
    public string? Description { get; set; }

    /// <summary>Server-detected content type used by the document viewer.</summary>
    [GridEdit(Visible = false)]
    public string ContentType { get; init; } = "";

    /// <summary>Scan processing state used by the extraction section to gate review actions.</summary>
    [GridEdit(Visible = false)]
    public DocumentProcessingStatus ProcessingStatus { get; init; }
}
