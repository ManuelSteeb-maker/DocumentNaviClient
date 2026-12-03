using System.Text.Json.Serialization;

namespace DocumentNavi.Models.Crm;

/// <summary>Per-document result emitted by background re-evaluation jobs.</summary>
public sealed class DocumentReevaluationOutcome
{
    /// <summary>Evaluated document identifier.</summary>
    public Guid DocumentId { get; set; }

    /// <summary>Whether the document was automatically approved.</summary>
    public bool Approved { get; set; }

    /// <summary>Whether the document stayed pending after evaluation.</summary>
    public bool StayedPending { get; set; }

    /// <summary>Whether evaluation failed for this document.</summary>
    public bool Failed { get; set; }

    /// <summary>User-safe localized backend reason code.</summary>
    public string? ReasonCode { get; set; }

    /// <summary>Eligibility reason codes that contributed to the decision.</summary>
    public List<string> EligibilityReasonCodes { get; set; } = [];

    /// <summary>Trigger that initiated this evaluation outcome.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<DocumentReevaluationTrigger>))]
    public DocumentReevaluationTrigger? Trigger { get; set; }
}
