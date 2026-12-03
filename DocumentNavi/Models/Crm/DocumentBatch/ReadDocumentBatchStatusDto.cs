namespace DocumentNavi.Models.Crm;

/// <summary>Resilient background batch snapshot for one scan job.</summary>
public sealed class ReadDocumentBatchStatusDto
{
    /// <summary>Batch job identifier.</summary>
    public Guid JobId { get; set; }

    /// <summary>Total item count.</summary>
    public int Total { get; set; }

    /// <summary>Pending item count.</summary>
    public int Pending { get; set; }

    /// <summary>Running item count.</summary>
    public int Running { get; set; }

    /// <summary>Succeeded item count.</summary>
    public int Succeeded { get; set; }

    /// <summary>Failed item count.</summary>
    public int Failed { get; set; }

    /// <summary>Retry exhausted item count.</summary>
    public int RetryExhausted { get; set; }

    /// <summary>Skipped item count.</summary>
    public int Skipped { get; set; }

    /// <summary>Per-document item status list.</summary>
    public List<ReadDocumentBatchItemStatusDto> Items { get; set; } = [];
}
