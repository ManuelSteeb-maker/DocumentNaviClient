namespace DocumentNavi.Models.Crm;

/// <summary>Request that queues bounded background re-evaluation for one category.</summary>
public sealed class ReevaluateDocumentExtractionsDto
{
    /// <summary>Background job identifier.</summary>
    public Guid JobId { get; set; }

    /// <summary>Category to re-evaluate.</summary>
    public Guid CategoryId { get; set; }

    /// <summary>Trigger used for auditing and policy decisions.</summary>
    public DocumentReevaluationTrigger Trigger { get; set; } = DocumentReevaluationTrigger.Manual;

    /// <summary>Optional maximum number of extractions to process.</summary>
    public int? BatchSize { get; set; }
}
