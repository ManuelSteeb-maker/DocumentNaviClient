namespace DocumentNavi.Services.Documents;

/// <summary>Scoped workspace context for the currently active document id.</summary>
public sealed class DocumentWorkspaceContextState
{
    /// <summary>Current document id for cross-page workspace navigation.</summary>
    public Guid? DocumentId { get; private set; }

    /// <summary>Updates the current workspace document id.</summary>
    public void SetDocumentId(Guid? documentId) => DocumentId = documentId is { } id && id != Guid.Empty ? id : null;
}
