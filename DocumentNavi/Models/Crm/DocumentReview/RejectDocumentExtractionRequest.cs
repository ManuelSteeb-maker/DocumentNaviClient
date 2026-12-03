namespace DocumentNavi.Models.Crm;

/// <summary>Versioned rejection request.</summary>
public sealed class RejectDocumentExtractionRequest
{
    /// <summary>Structured numeric rejection reason.</summary>
    public DocumentRejectionReason ReasonCode { get; set; }
    /// <summary>Optional reviewer comment, limited to 2000 characters.</summary>
    public string? Comment { get; set; }
    /// <summary>Version on which this decision was based.</summary>
    public Guid RowVersion { get; set; }
}
