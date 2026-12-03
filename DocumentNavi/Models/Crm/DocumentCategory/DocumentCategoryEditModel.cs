using Razor.Components.Common;
using Razor.Components.GenericEdit;
using System.ComponentModel.DataAnnotations;

namespace DocumentNavi.Models.Crm;

/// <summary>Editable document category, mirrors the backend CreateDocumentCategoryDto and UpdateDocumentCategoryDto.</summary>
public sealed class DocumentCategoryEditModel : EditModelBase, IHasId<Guid>
{
    /// <summary>Identifier of an already persisted category.</summary>
    [GridEdit(Visible = false)]
    public Guid Id { get; set; }

    /// <summary>Unique key, required and only editable on create.</summary>
    [Required, StringLength(100)]
    [GridEdit(DisplayName = "DocumentCategory.Key", Required = true)]
    public string Key { get; set; } = string.Empty;

    /// <summary>Required display name, limited to 200 characters.</summary>
    [Required, StringLength(200)]
    [GridEdit(DisplayName = "DocumentCategory.Name", Required = true)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Optional description, limited to 2,000 characters.</summary>
    [StringLength(2000)]
    [GridEdit(DisplayName = "DocumentCategory.Description", Size = EditFieldSize.Large)]
    public string? Description { get; set; }

    /// <summary>Business type of documents in this category.</summary>
    [GridEdit(DisplayName = "DocumentCategory.DocumentType")]
    public DocumentType DocumentType { get; set; } = DocumentType.Other;

    /// <summary>Direction of documents in this category.</summary>
    [GridEdit(DisplayName = "DocumentCategory.Direction")]
    public DocumentDirection Direction { get; set; } = DocumentDirection.None;

    /// <summary>Whether the category can be assigned to documents.</summary>
    [GridEdit(DisplayName = "DocumentCategory.IsActive")]
    public bool IsActive { get; set; } = true;

    /// <summary>Optional prebuilt Document Intelligence model; null uses the configured default.</summary>
    [GridEdit(
        DisplayName = "DocumentCategory.PrebuiltDocumentModel",
        ReferenceDataEndpoint = "api/PrebuiltDocumentModel",
        ReferenceDataDisplayProperty = "modelId",
        ReferenceDataValueProperty = "id",
        ReferenceDataInactiveProperty = "isActive")]
    public Guid? PrebuiltDocumentModelId { get; set; }

    /// <summary>Optional keyword hints that help the classifier recognize documents of this category.</summary>
    [StringLength(2000)]
    [GridEdit(DisplayName = "DocumentCategory.Keywords", Size = EditFieldSize.Large)]
    public string Keywords { get; set; } = string.Empty;

    /// <summary>Minimum classification confidence between 0 and 1 required for automatic approval.</summary>
    [Range(typeof(decimal), "0", "1")]
    [GridEdit(DisplayName = "DocumentCategory.AutoApproveConfidence")]
    public decimal AutoApproveConfidence { get; set; } = 0.85m;

    /// <summary>Automation mode of the category.</summary>
    [GridEdit(DisplayName = "DocumentCategory.AutomationMode")]
    public DocumentCategoryAutomationMode AutomationMode { get; set; } = DocumentCategoryAutomationMode.Learning;

    /// <summary>Whether to auto-promote from learning mode when readiness criteria are met.</summary>
    [GridEdit(DisplayName = "DocumentCategory.AutoPromoteFromLearning")]
    public bool AutoPromoteFromLearning { get; set; }
}
