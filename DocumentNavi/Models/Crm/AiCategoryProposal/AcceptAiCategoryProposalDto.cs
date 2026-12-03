namespace DocumentNavi.Models.Crm;

/// <summary>Accepted settings of an AI category proposal.</summary>
public sealed class AcceptAiCategoryProposalDto
{
    /// <summary>Final display name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Business type of documents.</summary>
    public DocumentType DocumentType { get; set; }

    /// <summary>Direction of documents.</summary>
    public DocumentDirection Direction { get; set; }

    /// <summary>Keyword hints for the classifier.</summary>
    public string Keywords { get; set; } = string.Empty;

    /// <summary>Optional prebuilt model identifier; null uses the configured default.</summary>
    public Guid? PrebuiltDocumentModelId { get; set; }

    /// <summary>Minimum classification confidence between 0 and 1 required for automatic approval.</summary>
    public decimal AutoApproveConfidence { get; set; }

    /// <summary>Automation mode of the accepted category.</summary>
    public DocumentCategoryAutomationMode AutomationMode { get; set; } = DocumentCategoryAutomationMode.Learning;

    /// <summary>Whether to auto-promote from learning mode when readiness criteria are met.</summary>
    public bool AutoPromoteFromLearning { get; set; }
}
