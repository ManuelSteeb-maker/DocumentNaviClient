namespace DocumentNavi.Models.Crm;

/// <summary>Result of resolving an AI category proposal, mirrors the backend response.</summary>
public sealed class ResolveAiCategoryProposalResultDto
{
    /// <summary>Number of documents that were updated by the decision.</summary>
    public int UpdatedDocumentCount { get; set; }
}
