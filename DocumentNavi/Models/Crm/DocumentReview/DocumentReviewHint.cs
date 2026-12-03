using System.Text.Json;

namespace DocumentNavi.Models.Crm;

/// <summary>Localized backend validation hint; related identities are not guessed as routes.</summary>
public sealed class DocumentReviewHint
{
    /// <summary>Semantic hint severity.</summary>
    public DocumentReviewHintSeverity Severity { get; set; }
    /// <summary>Localization code.</summary>
    public string Code { get; set; } = "";
    /// <summary>Named localization arguments.</summary>
    public Dictionary<string, JsonElement>? Arguments { get; set; }
    /// <summary>Named arguments supplied under the backend's compact args property.</summary>
    public Dictionary<string, JsonElement>? Args { get; set; }
    /// <summary>Optional related domain entity identifier.</summary>
    public Guid? RelatedEntityId { get; set; }
    /// <summary>Optional field affected by this extraction-wide hint.</summary>
    public string? FieldKey { get; set; }
}
