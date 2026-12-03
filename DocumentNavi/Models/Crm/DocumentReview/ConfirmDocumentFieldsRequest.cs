namespace DocumentNavi.Models.Crm;

/// <summary>Versioned field confirmation request.</summary>
public sealed class ConfirmDocumentFieldsRequest
{
    /// <summary>Persisted field identities to confirm.</summary>
    public List<Guid> FieldIds { get; set; } = [];
    /// <summary>Version on which this confirmation was based.</summary>
    public Guid RowVersion { get; set; }
}
