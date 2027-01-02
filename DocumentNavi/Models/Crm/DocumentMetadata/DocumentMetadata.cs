using Razor.Components.Common;
using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Crm;

/// <summary>Document metadata returned by the backend; review decisions belong to extraction records.</summary>
public sealed class DocumentMetadata : IHasId<Guid>
{
    /// <summary>Stable identifier used independently of processing.</summary>
    [GridColumn(Visible = false)]
    public Guid Id { get; set; }

    /// <summary>Folder assigned by the backend, or null when the document is unassigned.</summary>
    [GridColumn(Visible = false)]
    public Guid? FolderId { get; set; }

    /// <summary>User-editable document title.</summary>
    [GridColumn(DisplayName = "Documents.Title")]
    public string Title { get; set; } = "";

    /// <summary>User-editable description.</summary>
    [GridColumn(DisplayName = "Documents.Description")]
    public string Description { get; set; } = "";

    /// <summary>Original filename, not a storage path.</summary>
    [GridColumn(DisplayName = "Documents.OriginalFileName")]
    public string OriginalFileName { get; set; } = "";

    /// <summary>Server-detected content type.</summary>
    [GridColumn(DisplayName = "Documents.ContentType")]
    public string ContentType { get; set; } = "";

    /// <summary>Persisted content length in bytes.</summary>
    [GridColumn(Visible = false, DisplayName = "Documents.SizeBytes")]
    public long ByteSize { get; set; }

    /// <summary>Persisted content length in megabytes.</summary>
    [GridColumn(DisplayName = "Documents.SizeMb")]
    public double SizeMb => ByteSize / 1024.0 / 1024.0;

    /// <summary>Scan processing state; Failed indicates the last scan failed.</summary>
    [GridColumn(DisplayName = "Documents.ProcessingStatus")]
    public DocumentProcessingStatus ProcessingStatus { get; set; }

    /// <summary>Whether the document is soft-deleted.</summary>
    [GridColumn(Visible = false)]
    public bool IsDeleted { get; set; }

    /// <summary>Audit comment associated with the document.</summary>
    [GridColumn(Visible = false)]
    public string Comment { get; set; } = "";

    /// <summary>Shared framework entity state; distinct from processing and review state.</summary>
    [GridColumn(Visible = false)]
    public int State { get; set; }

    /// <summary>Latest failed stage, available as a server-side column filter.</summary>
    [GridColumn(DisplayName = "Documents.LastFailedStep")]
    public DocumentPipelineStep? LastFailedStep { get; set; }

    /// <summary>Backend aggregate pipeline state.</summary>
    [GridColumn(Visible = true, DisplayName = "Documents.PipelineState")]
    public DocumentPipelineState PipelineState { get; set; }

    /// <summary>Category key selected by the latest classification snapshot.</summary>
    [GridColumn(Visible = false)]
    public string? ClassificationCategoryKey { get; set; }

    /// <summary>Category name selected by the latest classification snapshot.</summary>
    [GridColumn(DisplayName = "Documents.Category")]
    public string? ClassificationCategoryName { get; set; }

    /// <summary>Outcome of the latest classification snapshot.</summary>
    [GridColumn(Visible = true, DisplayName = "Documents.ClassificationOutcome")]
    public DocumentClassificationOutcome? ClassificationOutcome { get; set; }

    /// <summary>Confidence of the latest classification snapshot.</summary>
    [GridColumn(DisplayName = "Documents.Confidence")]
    public decimal? ClassificationConfidence { get; set; }

    /// <summary>Machine-readable reason for the latest classification outcome.</summary>
    [GridColumn(Visible = true, DisplayName = "Documents.ClassificationReasonCode")]
    public string? ClassificationReasonCode { get; set; }

    /// <summary>Source of the latest classification decision.</summary>
    [GridColumn(Visible = true, DisplayName = "Documents.ClassificationDecisionSource")]
    public string? ClassificationDecisionSource { get; set; }

    /// <summary>Available explanation for the latest classification decision.</summary>
    [GridColumn(Visible = true, DisplayName = "Documents.ClassificationDecisionReason")]
    public string? ClassificationDecisionReason { get; set; }
}
