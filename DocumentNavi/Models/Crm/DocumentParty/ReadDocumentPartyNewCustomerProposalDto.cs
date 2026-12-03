using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm;

/// <summary>One unmatched party proposal that can be created as a new customer.</summary>
public sealed class ReadDocumentPartyNewCustomerProposalDto
{
    /// <summary>Candidate identity used for proposal decisions.</summary>
    public Guid CandidateId { get; set; }

    /// <summary>Proposed party role.</summary>
    public DocumentPartyRole Role { get; set; }

    /// <summary>Current proposal status.</summary>
    public DocumentPartyMatchStatus Status { get; set; }

    /// <summary>Machine-readable explanation code for diagnostics/localization.</summary>
    public string ExplanationCode { get; set; } = string.Empty;

    /// <summary>Supporting evidence for this proposal.</summary>
    public List<ReadDocumentPartyIdentifierEvidenceDto> Evidence { get; set; } = [];

    /// <summary>Proposed customer title.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Proposed family name.</summary>
    public string FamilyName { get; set; } = string.Empty;

    /// <summary>Proposed given name.</summary>
    public string GivenName { get; set; } = string.Empty;

    /// <summary>Optional proposed company name.</summary>
    public string? CompanyName { get; set; }

    /// <summary>Optional proposed IBAN.</summary>
    public string? Iban { get; set; }

    /// <summary>Optional proposed VAT identifier.</summary>
    public string? VatId { get; set; }

    /// <summary>Optional reviewer decision comment.</summary>
    public string? DecisionComment { get; set; }

    /// <summary>Reviewer identity that decided this proposal.</summary>
    public string? DecidedBy { get; set; }

    /// <summary>Decision timestamp in UTC.</summary>
    public DateTime? DecidedAt { get; set; }

    /// <summary>Additional backend payload retained for forward compatibility.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Data { get; set; } = [];
}
