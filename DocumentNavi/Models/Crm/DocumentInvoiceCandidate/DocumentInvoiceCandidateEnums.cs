using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm;

/// <summary>Invoice kind inferred from extraction evidence.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DocumentInvoiceKind>))]
public enum DocumentInvoiceKind
{
    /// <summary>Kind is unknown.</summary>
    Unknown = 0,
    /// <summary>Incoming invoice.</summary>
    Incoming = 1,
    /// <summary>Outgoing invoice.</summary>
    Outgoing = 2
}

/// <summary>Lifecycle status of an invoice candidate.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DocumentInvoiceCandidateStatus>))]
public enum DocumentInvoiceCandidateStatus
{
    /// <summary>Candidate requires review.</summary>
    Pending = 0,
    /// <summary>Candidate has been validated.</summary>
    Validated = 1,
    /// <summary>Candidate has been rejected.</summary>
    Rejected = 2,
    /// <summary>Candidate was superseded by a newer candidate.</summary>
    Superseded = 3
}

/// <summary>Reviewer decision for an invoice candidate.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DocumentInvoiceCandidateDecision>))]
public enum DocumentInvoiceCandidateDecision
{
    /// <summary>Apply corrections to the candidate.</summary>
    Correct = 0,
    /// <summary>Confirm the candidate without corrections.</summary>
    Confirm = 1,
    /// <summary>Reject the candidate.</summary>
    Reject = 2
}

/// <summary>Tax semantics classification for invoice lines and buckets.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DocumentInvoiceTaxSemantics>))]
public enum DocumentInvoiceTaxSemantics
{
    /// <summary>Tax semantics are unknown.</summary>
    Unknown = 0,
    /// <summary>Taxable amount.</summary>
    Taxable = 1,
    /// <summary>Tax exempt amount.</summary>
    Exempt = 2,
    /// <summary>Reverse charge amount.</summary>
    ReverseCharge = 3,
    /// <summary>Special scheme amount.</summary>
    SpecialScheme = 4,
    /// <summary>Out-of-scope amount.</summary>
    OutOfScope = 5
}

/// <summary>Lineage origin for candidate fields.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DocumentInvoiceCandidateLineageKind>))]
public enum DocumentInvoiceCandidateLineageKind
{
    /// <summary>Directly extracted lineage.</summary>
    Direct = 0,
    /// <summary>Human-corrected lineage.</summary>
    HumanCorrected = 1,
    /// <summary>Deterministic lineage.</summary>
    Deterministic = 2
}

/// <summary>Evidence origin kind for extracted fields.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DocumentFieldEvidenceKind>))]
public enum DocumentFieldEvidenceKind
{
    /// <summary>Evidence kind is unknown.</summary>
    Unknown = 0,
    /// <summary>Evidence extracted from source.</summary>
    Extracted = 1,
    /// <summary>Evidence inferred from other signals.</summary>
    Inferred = 2,
    /// <summary>Evidence calculated from values.</summary>
    Calculated = 3
}

