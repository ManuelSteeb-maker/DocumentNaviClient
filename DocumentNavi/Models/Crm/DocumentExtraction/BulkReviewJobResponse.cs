namespace DocumentNavi.Models.Crm;

/// <summary>Accepted response of a bulk review request.</summary>
public sealed class BulkReviewJobResponse
{
    /// <summary>Identifier of the background bulk review job.</summary>
    public Guid JobId { get; set; }
}
