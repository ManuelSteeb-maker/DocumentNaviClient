namespace DocumentNavi.Models.Crm;

/// <summary>One persisted stage of a document scan attempt.</summary>
public sealed class ReadDocumentProcessingStepDto
{
    /// <summary>Record identifier.</summary>
    public Guid Id { get; set; }
    /// <summary>Document identifier.</summary>
    public Guid DocumentId { get; set; }
    /// <summary>Processing stage.</summary>
    public DocumentProcessingStep Step { get; set; }
    /// <summary>Execution state.</summary>
    public DocumentProcessingStepState State { get; set; }
    /// <summary>UTC start time.</summary>
    public DateTimeOffset? StartedAt { get; set; }
    /// <summary>UTC completion time.</summary>
    public DateTimeOffset? FinishedAt { get; set; }
    /// <summary>Model used by this stage.</summary>
    public string? ModelId { get; set; }
    /// <summary>User-safe error code; raw service errors are never displayed.</summary>
    public string? ErrorCode { get; set; }
    /// <summary>Backend user-safe message; the UI prefers localized generic feedback.</summary>
    public string? ErrorMessage { get; set; }
    /// <summary>Scan attempt number.</summary>
    public int Attempt { get; set; }
}
