namespace DocumentNavi.Models.Crm;

/// <summary>Accepted response containing the re-evaluation job identifier.</summary>
public sealed class ReevaluateDocumentExtractionsJobDto
{
    /// <summary>Identifier of the queued job.</summary>
    public Guid JobId { get; set; }
}
