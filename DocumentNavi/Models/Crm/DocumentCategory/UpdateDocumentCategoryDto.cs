namespace DocumentNavi.Models.Crm;

/// <summary>Partial update of a document category, mirrors the backend UpdateDocumentCategoryDto. Null fields are left unchanged.</summary>
public sealed class UpdateDocumentCategoryDto
{
    /// <summary>New name, or null to leave unchanged.</summary>
    public string? Name { get; set; }

    /// <summary>New description, or null to leave unchanged.</summary>
    public string? Description { get; set; }

    /// <summary>New business type, or null to leave unchanged.</summary>
    public DocumentType? DocumentType { get; set; }

    /// <summary>New direction, or null to leave unchanged.</summary>
    public DocumentDirection? Direction { get; set; }

    /// <summary>New active flag, or null to leave unchanged.</summary>
    public bool? IsActive { get; set; }

    /// <summary>New approval state, or null to leave unchanged. Used to approve or reject AI-suggested categories.</summary>
    public DocumentApprovalStatus? ApprovalStatus { get; set; }

    /// <summary>New prebuilt model identifier, or null to leave unchanged.</summary>
    public Guid? PrebuiltDocumentModelId { get; set; }

    /// <summary>New keyword hints, or null to leave unchanged.</summary>
    public string? Keywords { get; set; }

    /// <summary>New auto-approval threshold, or null to leave unchanged.</summary>
    public decimal? AutoApproveConfidence { get; set; }

    /// <summary>New automation mode, or null to leave unchanged.</summary>
    public DocumentCategoryAutomationMode? AutomationMode { get; set; }

    /// <summary>New auto-promote flag, or null to leave unchanged.</summary>
    public bool? AutoPromoteFromLearning { get; set; }
}
