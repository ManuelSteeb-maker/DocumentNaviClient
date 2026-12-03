namespace DocumentNavi.Models.Crm;

/// <summary>Request that queues policy-triggered re-evaluation for explicit or auto-selected categories.</summary>
public sealed class ReevaluatePolicyDocumentExtractionsDto
{
    /// <summary>Background job identifier.</summary>
    public Guid JobId { get; set; }

    /// <summary>Optional explicit categories to include.</summary>
    public List<Guid>? CategoryIds { get; set; }

    /// <summary>Optional maximum number of extractions to process.</summary>
    public int? BatchSize { get; set; }
}
