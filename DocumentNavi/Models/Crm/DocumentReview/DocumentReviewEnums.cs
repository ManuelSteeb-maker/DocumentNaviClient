namespace DocumentNavi.Models.Crm;

/// <summary>Backend hint severity, serialized as an integer.</summary>
public enum DocumentReviewHintSeverity
{
    /// <summary>Informational hint.</summary>
    Info,
    /// <summary>Review warning.</summary>
    Warning,
    /// <summary>Validation error.</summary>
    Error
}

/// <summary>Server-owned queue facets sharing the same filtering and sorting as neighbours.</summary>
public enum DocumentReviewFacet
{
    /// <summary>Every review item.</summary>
    All,
    /// <summary>Items awaiting review.</summary>
    Pending,
    /// <summary>Items with proposed categories.</summary>
    NewCategory,
    /// <summary>Items with uncertain fields.</summary>
    LowConfidence,
    /// <summary>Failed extractions.</summary>
    Failed,
    /// <summary>Approved items.</summary>
    Approved,
    /// <summary>Rejected items.</summary>
    Rejected
}

/// <summary>Backend rejection reasons, serialized as numeric values zero through four.</summary>
public enum DocumentRejectionReason
{
    /// <summary>Incorrect category.</summary>
    WrongCategory,
    /// <summary>Unreadable source.</summary>
    Unreadable,
    /// <summary>Duplicate document.</summary>
    Duplicate,
    /// <summary>Irrelevant document.</summary>
    NotRelevant,
    /// <summary>Another reason.</summary>
    Other
}
