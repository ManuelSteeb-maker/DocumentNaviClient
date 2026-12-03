namespace DocumentNavi.Models.Crm;

/// <summary>Business direction of documents in a category, mirrors the backend DocumentDirection enum.</summary>
public enum DocumentDirection
{
    /// <summary>The direction does not apply or is unknown.</summary>
    None = 0,

    /// <summary>The document was received, for example a supplier invoice.</summary>
    Incoming = 1,

    /// <summary>The document was issued, for example a customer invoice.</summary>
    Outgoing = 2
}
