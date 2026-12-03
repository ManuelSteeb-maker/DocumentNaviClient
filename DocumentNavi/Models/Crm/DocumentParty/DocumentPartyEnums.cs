using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm;

/// <summary>Party role inferred from extraction evidence.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DocumentPartyRole>))]
public enum DocumentPartyRole
{
    /// <summary>Role is unknown.</summary>
    Unknown,
    /// <summary>Document issuer.</summary>
    Issuer,
    /// <summary>Document recipient.</summary>
    Recipient,
    /// <summary>Supplier party.</summary>
    Supplier,
    /// <summary>Authority party.</summary>
    Authority
}

/// <summary>Normalized identifier type used in party matching evidence.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DocumentPartyIdentifierKind>))]
public enum DocumentPartyIdentifierKind
{
    /// <summary>Identifier kind is unknown.</summary>
    Unknown = 0,
    /// <summary>Normalized party name identifier.</summary>
    Name = 1,
    /// <summary>IBAN bank identifier.</summary>
    Iban = 2,
    /// <summary>VAT identifier.</summary>
    VatId = 3,
    /// <summary>Tax identifier.</summary>
    TaxId = 4,
    /// <summary>Commercial/company registration number.</summary>
    RegistrationNumber = 5,
    /// <summary>BIC/SWIFT identifier.</summary>
    Bic = 6,
    /// <summary>Email identifier.</summary>
    Email = 7,
    /// <summary>Phone identifier.</summary>
    Phone = 8,
    /// <summary>Free-form/custom identifier.</summary>
    Custom = 9
}

/// <summary>Reviewable party-candidate status.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DocumentPartyMatchStatus>))]
public enum DocumentPartyMatchStatus
{
    /// <summary>Candidate is proposed and undecided.</summary>
    Proposed,
    /// <summary>Candidate was confirmed by a reviewer.</summary>
    Confirmed,
    /// <summary>Candidate was rejected by a reviewer.</summary>
    Rejected
}

/// <summary>Reviewer decision on one party candidate.</summary>
public enum DocumentPartyMatchDecision
{
    /// <summary>Confirm the candidate.</summary>
    Confirm = 1,
    /// <summary>Reject the candidate.</summary>
    Reject = 2
}
