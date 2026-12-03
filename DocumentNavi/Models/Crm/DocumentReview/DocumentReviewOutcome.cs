namespace DocumentNavi.Models.Crm;

/// <summary>Per-document result emitted by the extraction job hub.</summary>
public sealed class DocumentReviewOutcome
{
    /// <summary>Reviewed document.</summary>
    public Guid DocumentId { get; set; }
    /// <summary>Whether the background review succeeded.</summary>
    public bool Succeeded { get; set; }
    /// <summary>User-safe backend reason code.</summary>
    public string? ReasonCode { get; set; }
}
