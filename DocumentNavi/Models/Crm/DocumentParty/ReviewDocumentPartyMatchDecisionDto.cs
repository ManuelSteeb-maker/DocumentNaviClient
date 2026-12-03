using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm;

/// <summary>Reviewer decision payload for one party candidate.</summary>
public sealed class ReviewDocumentPartyMatchDecisionDto
{
    /// <summary>Candidate identity to review.</summary>
    public Guid CandidateId { get; set; }

    /// <summary>Reviewer decision.</summary>
    [JsonConverter(typeof(JsonNumberEnumConverter<DocumentPartyMatchDecision>))]
    public DocumentPartyMatchDecision Decision { get; set; }

    /// <summary>Extraction row version from the latest party match result.</summary>
    public string RowVersion { get; set; } = string.Empty;

    /// <summary>Optional reviewer comment.</summary>
    public string? Comment { get; set; }

    /// <summary>Optional validity start date for the decision.</summary>
    public DateOnly? ValidFrom { get; set; }

    /// <summary>Optional validity end date for the decision.</summary>
    public DateOnly? ValidTo { get; set; }
}
