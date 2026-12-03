namespace DocumentNavi.Models.Crm;

/// <summary>The queue API wraps its paginated items and facet counts.</summary>
public sealed class DocumentReviewQueueResponse
{
    /// <summary>Backend grid envelope.</summary>
    public Razor.Grid.GridResponse<DocumentReviewQueueItem> Items { get; set; } = new();
    /// <summary>Counts keyed by server facet name.</summary>
    public Dictionary<string, int> FacetCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
