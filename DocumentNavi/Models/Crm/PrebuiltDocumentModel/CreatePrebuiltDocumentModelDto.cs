namespace DocumentNavi.Models.Crm;

/// <summary>Create request for a prebuilt Document Intelligence model, mirrors the backend CreatePrebuiltDocumentModelDto.</summary>
public sealed class CreatePrebuiltDocumentModelDto
{
    /// <summary>Document Intelligence model identifier.</summary>
    public string ModelId { get; set; } = string.Empty;

    /// <summary>Description of the document types this model is built for.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Whether the model can be selected.</summary>
    public bool IsActive { get; set; } = true;
}
