using Razor.Components.Common;
using Razor.Components.GenericGrid;

namespace DocumentNavi.Models.Crm;

/// <summary>Metadata returned after the backend has persisted an original document.</summary>
public sealed class DocumentMetadata : IHasId<Guid>
{
    /// <summary>Stable identifier used independently of processing.</summary>
    [GridColumn(Visible = false)]
    public Guid Id { get; set; }

    /// <summary>User-editable document title.</summary>
    [GridColumn(DisplayName = "Documents.Title")]
    public string Title { get; set; } = "";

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

    /// <summary>Optional description.</summary>
    [GridColumn(DisplayName = "Documents.Description")]
    public string? Description { get; set; }

    /// <summary>Scan processing state; Failed indicates the last scan failed.</summary>
    [GridColumn(DisplayName = "Documents.ProcessingStatus")]
    public DocumentProcessingStatus ProcessingStatus { get; set; }

    /// <summary>Assigned category name returned by the list endpoint.</summary>
    [GridColumn(DisplayName = "Documents.Category")]
    public string? CategoryName { get; set; }
    /// <summary>Classification confidence returned by the list endpoint.</summary>
    [GridColumn(DisplayName = "Documents.Confidence")]
    public decimal? ClassificationConfidence { get; set; }
    /// <summary>Review decision.</summary>
    [GridColumn(DisplayName = "Documents.Review")]
    public DocumentApprovalStatus ApprovalStatus { get; set; }
    /// <summary>Latest failed stage, available as a server-side column filter.</summary>
    [GridColumn(DisplayName = "Documents.LastFailedStep")]
    public DocumentProcessingStep? LastFailedStep { get; set; }
    /// <summary>Backend aggregate pipeline state.</summary>
    [GridColumn(Visible = false)]
    public DocumentPipelineState? PipelineState { get; set; }
}
