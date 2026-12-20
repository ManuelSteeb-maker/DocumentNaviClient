using Razor.Components.Common;
using Razor.Components.GenericEdit;
using Razor.Components.GenericGrid;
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
    [GridEdit(ReadOnly = true, Visible = true, DisplayName = "Documents.ProcessingStatus")]
    public DocumentProcessingStatus ProcessingStatus { get; init; }

    /// <summary>Latest failed stage, available as a server-side column filter.</summary>
    [GridEdit(ReadOnly = true, Visible = true, DisplayName = "Documents.LastFailedStep")]
    public DocumentPipelineStep? LastFailedStep { get; set; }

    /// <summary>Backend aggregate pipeline state.</summary>
    [GridEdit(ReadOnly = true, Visible = true, DisplayName = "Documents.PipelineState")]
    public DocumentPipelineState PipelineState { get; set; }

    /// <summary>Category name selected by the latest classification snapshot.</summary>
    [GridEdit(DisplayName = "Documents.Category")]
    public string? ClassificationCategoryName { get; set; }

    /// <summary>Outcome of the latest classification snapshot.</summary>
    [GridEdit(ReadOnly = true, Visible = true, DisplayName = "Documents.ClassificationOutcome")]
    public DocumentClassificationOutcome? ClassificationOutcome { get; set; }

    /// <summary>Confidence of the latest classification snapshot.</summary>
    [GridEdit(ReadOnly = true, Visible = true, DisplayName = "Documents.Confidence")]
    public decimal? ClassificationConfidence { get; set; }

    /// <summary>Machine-readable reason for the latest classification outcome.</summary>
    [GridEdit(ReadOnly = true, Visible = true, DisplayName = "Documents.ClassificationReasonCode")]
    public string? ClassificationReasonCode { get; set; }

    /// <summary>Source of the latest classification decision.</summary>
    [GridEdit(ReadOnly = true, Visible = true, DisplayName = "Documents.ClassificationDecisionSource")]
    public string? ClassificationDecisionSource { get; set; }

    /// <summary>Available explanation for the latest classification decision.</summary>
    [GridEdit(ReadOnly = true, Visible = true, DisplayName = "Documents.ClassificationDecisionReason")]
    public string? ClassificationDecisionReason { get; set; }
}
