using Razor.Components.Common;
using Razor.Components.GenericGrid;
using DocumentNavi.Models.Masterdata.Localization;

namespace DocumentNavi.Models.Crm;

/// <summary>Read model of a document category, mirrors the backend ReadDocumentCategoryDto.</summary>
public sealed class ReadDocumentCategoryDto : IHasId<Guid>
{
    /// <summary>Stable category identifier.</summary>
    [GridColumn(Visible = false)]
    public Guid Id { get; set; }

    /// <summary>Unique category key, for example INVOICE_INCOMING.</summary>
    [GridColumn(DisplayName = "DocumentCategory.Key")]
    public string Key { get; set; } = string.Empty;

    /// <summary>Display name of the category.</summary>
    [GridColumn(DisplayName = "DocumentCategory.Name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Description of the category.</summary>
    [GridColumn(Visible = false, DisplayName = "DocumentCategory.Description")]
    public string Description { get; set; } = string.Empty;

    /// <summary>Business type of documents in this category.</summary>
    [GridColumn(DisplayName = "DocumentCategory.DocumentType")]
    public DocumentType DocumentType { get; set; }

    /// <summary>Direction of documents in this category.</summary>
    [GridColumn(DisplayName = "DocumentCategory.Direction")]
    public DocumentDirection Direction { get; set; }

    /// <summary>Whether the category can be assigned to documents.</summary>
    [GridColumn(DisplayName = "DocumentCategory.IsActive")]
    public bool IsActive { get; set; }
    /// <summary>Whether this category has been soft-deleted.</summary>
    [GridColumn(Visible = false)]
    public bool IsDeleted { get; set; }

    /// <summary>Whether the category was proposed by the AI.</summary>
    [GridColumn(DisplayName = "DocumentCategory.IsAiSuggested")]
    public bool IsAiSuggested { get; set; }

    /// <summary>Approval state; AI-proposed categories start as Pending.</summary>
    [GridColumn(DisplayName = "DocumentCategory.ApprovalStatus")]
    public DocumentApprovalStatus ApprovalStatus { get; set; }

    /// <summary>Document Intelligence model identifier of the joined prebuilt model, or null when the default is used.</summary>
    [GridColumn(DisplayName = "DocumentCategory.ModelId")]
    public string? ModelId { get; set; }

    /// <summary>Foreign key of the prebuilt model, used for filtering.</summary>
    [GridColumn(Visible = false)]
    public Guid? PrebuiltDocumentModelId { get; set; }

    /// <summary>Comment associated with the document category.</summary>
    [GridColumn(DisplayName = "DocumentCategory.Comment")]
    public string? Comment { get; set; }

    /// <summary>State associated with the document category.</summary>
    [GridColumn(DisplayName = "DocumentCategory.State")]
    public EntityState? State { get; set; }

    /// <summary>Keywords associated with the document category.</summary>
    [GridColumn(DisplayName = "DocumentCategory.Keywords")]
    public string Keywords { get; set; } = string.Empty;

    /// <summary>Gets or sets the confidence score required for automatic approval.</summary>
    [GridColumn(DisplayName = "DocumentCategory.AutoApproveConfidence")]
    public decimal AutoApproveConfidence { get; set; } = 0.85m;

    /// <summary>Automation mode of the category.</summary>
    [GridColumn(DisplayName = "DocumentCategory.AutomationMode")]
    public DocumentCategoryAutomationMode AutomationMode { get; set; } = DocumentCategoryAutomationMode.Learning;

    /// <summary>Whether the category should auto-promote from learning mode when readiness is reached.</summary>
    [GridColumn(DisplayName = "DocumentCategory.AutoPromoteFromLearning")]
    public bool AutoPromoteFromLearning { get; set; }

    /// <summary>Readiness metrics for automation decisions.</summary>
    [GridColumn(Visible = false)]
    public ReadDocumentCategoryAutomationReadinessDto? AutomationReadiness { get; set; }
}
