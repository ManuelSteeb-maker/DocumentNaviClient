using DocumentNavi.Models.Crm.DocumentExtraction;

namespace DocumentNavi.Models.Crm;

/// <summary>Editable review data, mirrors the backend UpdateDocumentExtractionDto.</summary>
public sealed class UpdateDocumentExtractionDto
{
    /// <summary>Reviewer-selected category identifier.</summary>
    public Guid? CategoryId { get; set; }

    /// <summary>Reviewer-edited suggested category name.</summary>
    public string? SuggestedCategoryName { get; set; }

    /// <summary>Corrected values of existing extracted fields.</summary>
    public List<UpdateDocumentExtractedFieldDto> Fields { get; set; } = [];
    /// <summary>Optional atomic approval decision; omitted for a draft-only save.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DocumentApprovalStatus? Decision { get; set; }
    /// <summary>Version of the extraction on which these edits were based.</summary>
    public Guid RowVersion { get; set; }
}
