namespace DocumentNavi.Models.Crm;

/// <summary>Resolve request for an AI category proposal, mirrors the backend ResolveAiCategoryProposalDto.</summary>
public sealed class ResolveAiCategoryProposalDto
{
    /// <summary>Identifier of the proposed category being resolved.</summary>
    public Guid CategoryId { get; set; }

    /// <summary>Decision taken by the admin.</summary>
    public AiCategoryProposalDecision Decision { get; set; }

    /// <summary>Accepted category settings, only set for <see cref="AiCategoryProposalDecision.Accept"/>.</summary>
    public AcceptAiCategoryProposalDto? Accept { get; set; }

    /// <summary>Existing category that receives the affected documents, only set for <see cref="AiCategoryProposalDecision.Merge"/>.</summary>
    public Guid? MergeIntoCategoryId { get; set; }

    /// <summary>Whether the affected documents are re-analyzed with the selected prebuilt model.</summary>
    public bool ReanalyzeAffectedDocuments { get; set; }

    /// <summary>Frontend-generated job identifier, registered for progress tracking before the request is sent.</summary>
    public Guid? JobId { get; set; }
}
