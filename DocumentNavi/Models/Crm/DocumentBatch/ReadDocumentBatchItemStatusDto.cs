using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm;

/// <summary>One document status entry from resilient batch processing snapshot.</summary>
public sealed class ReadDocumentBatchItemStatusDto
{
    /// <summary>Processed document identifier.</summary>
    public Guid DocumentId { get; set; }

    /// <summary>Current attempt number.</summary>
    public int Attempt { get; set; }

    /// <summary>Current item state (Pending, Running, Succeeded, Failed, RetryExhausted, Skipped).</summary>
    [JsonConverter(typeof(DocumentBatchItemStateJsonConverter))]
    public string State { get; set; } = string.Empty;

    /// <summary>Retry count already consumed by the worker.</summary>
    public int RetryCount { get; set; }

    /// <summary>True when backend retry budget is exhausted for this item.</summary>
    public bool IsRetryExhausted { get; set; }

    /// <summary>Stable machine-readable error code.</summary>
    public string? ErrorCode { get; set; }

    /// <summary>User-safe backend error message.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>UTC timestamp of last state change.</summary>
    public DateTime LastUpdatedAt { get; set; }
}
