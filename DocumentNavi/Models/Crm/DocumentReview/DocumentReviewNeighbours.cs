namespace DocumentNavi.Models.Crm;

/// <summary>Neighbours in the complete filtered queue, not merely its loaded page.</summary>
public sealed class DocumentReviewNeighbours
{
    /// <summary>Previous document identity.</summary>
    public Guid? PreviousDocumentId { get; set; }
    /// <summary>Next document identity.</summary>
    public Guid? NextDocumentId { get; set; }
    /// <summary>One-based server position.</summary>
    public int Position { get; set; }
    /// <summary>Complete filtered queue size.</summary>
    public int Total { get; set; }
}
