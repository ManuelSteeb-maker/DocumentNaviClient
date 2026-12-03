namespace DocumentNavi.Models.Crm;

/// <summary>Partial update of a prebuilt Document Intelligence model, mirrors the backend UpdatePrebuiltDocumentModelDto. Null fields are left unchanged.</summary>
public sealed class UpdatePrebuiltDocumentModelDto
{
    /// <summary>New model identifier, or null to leave unchanged.</summary>
    public string? ModelId { get; set; }

    /// <summary>New description, or null to leave unchanged.</summary>
    public string? Description { get; set; }

    /// <summary>New active flag, or null to leave unchanged.</summary>
    public bool? IsActive { get; set; }
}
