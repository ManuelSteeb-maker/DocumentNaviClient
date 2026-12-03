namespace DocumentNavi.Models.Crm;

/// <summary>Business type of a document, mirrors the backend DocumentType enum.</summary>
public enum DocumentType
{
    /// <summary>A document type that is not classified further.</summary>
    Other = 0,

    /// <summary>An invoice, either incoming or outgoing.</summary>
    Invoice = 1,

    /// <summary>A contract.</summary>
    Contract = 2
}

/// <summary>Approval state of an AI classification, mirrors the backend DocumentApprovalStatus enum.</summary>
public enum DocumentMonetaryAggregateKind
{
    /// <summary>Extraction-derived candidate value, never a posted accounting total.</summary>
    ExtractionCandidate = 0,

    /// <summary>Value from an explicitly selected authoritative accounting source.</summary>
    AuthoritativeAccounting = 1
}

/// <summary>Availability of a posted or authoritative accounting value.</summary>
public enum DocumentAccountingValueStatus
{
    /// <summary>No authoritative source or usable accounting value is available.</summary>
    Unavailable = 0,

    /// <summary>Only extraction-candidate evidence is available.</summary>
    CandidateOnly = 1,

    /// <summary>An explicitly selected authoritative accounting value is available.</summary>
    Authoritative = 2
}

/// <summary>Independent financial-readiness state of extraction evidence.</summary>
public enum DocumentFinancialReadinessStatus
{
    /// <summary>Financial readiness has not been evaluated.</summary>
    NotEvaluated = 0,

    /// <summary>The extraction is not financially ready.</summary>
    NotReady = 1,

    /// <summary>The extraction evidence is financially ready for downstream handling.</summary>
    Ready = 2
}

/// <summary>Target extraction run selection for detail reads.</summary>
public enum DocumentExtractionReadTarget
{
    /// <summary>The current extraction run.</summary>
    Current = 0,

    /// <summary>The accepted extraction run.</summary>
    Accepted = 1
}

public enum DocumentApprovalStatus
{
    /// <summary>The item is waiting for a reviewer decision.</summary>
    Pending = 0,

    /// <summary>A reviewer has approved the item.</summary>
    Approved = 1,

    /// <summary>A reviewer has rejected the item.</summary>
    Rejected = 2
}

/// <summary>Level of a node in the extraction tree.</summary>
public enum ExtractionNodeKind
{
    /// <summary>A category aggregate row.</summary>
    Category,

    /// <summary>A document row inside a category.</summary>
    Document,

    /// <summary>An extracted field row inside a document.</summary>
    Field
}

/// <summary>Trigger that initiated document extraction re-evaluation.</summary>
public enum DocumentReevaluationTrigger
{
    /// <summary>Category acceptance triggered re-evaluation.</summary>
    CategoryAccepted,

    /// <summary>Category merge triggered re-evaluation.</summary>
    CategoryMerged,

    /// <summary>Learning-to-on promotion triggered re-evaluation.</summary>
    LearningPromoted,

    /// <summary>Policy change triggered re-evaluation.</summary>
    PolicyChanged,

    /// <summary>Manual trigger.</summary>
    Manual
}
