using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm;

/// <summary>One tenant-scoped party match candidate for review.</summary>
public sealed class ReadDocumentPartyMatchDto
{
    /// <summary>Candidate identity used for review decisions.</summary>
    public Guid CandidateId { get; set; }

    /// <summary>Matched party role.</summary>
    public DocumentPartyRole Role { get; set; }

    /// <summary>Matched customer identity anchor.</summary>
    public Guid CustomerId { get; set; }

    /// <summary>Matched customer display name.</summary>
    public string CustomerDisplayName { get; set; } = string.Empty;

    /// <summary>Current candidate review status.</summary>
    public DocumentPartyMatchStatus Status { get; set; }

    /// <summary>Machine-readable explanation code for diagnostics/localization.</summary>
    public string ExplanationCode { get; set; } = string.Empty;

    /// <summary>Supporting evidence for this candidate.</summary>
    public List<ReadDocumentPartyIdentifierEvidenceDto> Evidence { get; set; } = [];

    /// <summary>Optional reviewer decision comment.</summary>
    public string? DecisionComment { get; set; }

    /// <summary>Reviewer identity that made the decision.</summary>
    public string? DecidedBy { get; set; }

    /// <summary>Decision timestamp in UTC.</summary>
    public DateTime? DecidedAt { get; set; }

    /// <summary>Optional validity period start for confirmed identity use.</summary>
    public DateOnly? ValidFrom { get; set; }

    /// <summary>Optional validity period end for confirmed identity use.</summary>
    public DateOnly? ValidTo { get; set; }

    /// <summary>True when duplicate evidence appears across candidates.</summary>
    public bool HasDuplicateEvidence { get; set; }

    /// <summary>True when conflicting identifiers were detected.</summary>
    public bool HasConflictingIdentifiers { get; set; }

    /// <summary>Additional backend payload retained for forward compatibility.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Data { get; set; } = [];
}
