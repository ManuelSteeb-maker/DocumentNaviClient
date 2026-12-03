namespace DocumentNavi.Models.Crm;

/// <summary>Decision an admin can take for an AI-proposed document category.</summary>
public enum AiCategoryProposalDecision
{
    /// <summary>Activate the proposed category, optionally with edited settings.</summary>
    Accept = 0,

    /// <summary>Move the affected documents into an existing category.</summary>
    Merge = 1,

    /// <summary>Drop the proposal; affected documents fall back to unclassified.</summary>
    Discard = 2
}
