namespace DocumentNavi.Models.Crm;

/// <summary>Create request for a manually added document category, mirrors the backend CreateDocumentCategoryDto.</summary>
public sealed class CreateDocumentCategoryDto
{
    /// <summary>Unique category key.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Display name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Description.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Business type of documents.</summary>
    public DocumentType DocumentType { get; set; }

    /// <summary>Direction of documents.</summary>
    public DocumentDirection Direction { get; set; }

    /// <summary>Whether the category can be assigned.</summary>
    public bool IsActive { get; set; }

    /// <summary>Optional prebuilt model identifier.</summary>
    public Guid? PrebuiltDocumentModelId { get; set; }

    /// <summary>Keyword hints.</summary>
    public string Keywords { get; set; } = string.Empty;

    /// <summary>Auto-approval threshold between 0 and 1.</summary>
    public decimal AutoApproveConfidence { get; set; } = 0.85m;

    /// <summary>Automation mode of the category.</summary>
    public DocumentCategoryAutomationMode AutomationMode { get; set; } = DocumentCategoryAutomationMode.Learning;

    /// <summary>Whether the category auto-promotes from learning mode when readiness is reached.</summary>
    public bool AutoPromoteFromLearning { get; set; }
}
