namespace DocumentNavi.Models.Crm;

/// <summary>Scan processing state of a document, mirrors the backend DocumentProcessingStatus enum.</summary>
public enum DocumentProcessingStatus
{
    /// <summary>The document is waiting to be scanned.</summary>
    Pending = 0,

    /// <summary>The document is being scanned.</summary>
    Processing = 1,

    /// <summary>The document was scanned successfully.</summary>
    Completed = 2,

    /// <summary>The last scan failed.</summary>
    Failed = 3
}
