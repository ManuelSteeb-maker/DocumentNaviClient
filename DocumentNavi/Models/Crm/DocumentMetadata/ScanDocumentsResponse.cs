namespace DocumentNavi.Models.Crm;

/// <summary>Response returned when a document scan job is started.</summary>
public sealed class ScanDocumentsResponse
{
    /// <summary>Identifier of the scan job used for SignalR progress updates.</summary>
    public Guid? ScanJobId { get; set; }
}
