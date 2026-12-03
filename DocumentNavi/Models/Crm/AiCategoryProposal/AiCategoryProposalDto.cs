namespace DocumentNavi.Models.Crm;

/// <summary>Open AI category proposal, mirrors the backend read model of api/DocumentCategory/ai-proposals.</summary>
public sealed class AiCategoryProposalDto
{
    /// <summary>Identifier of the proposed category.</summary>
    public Guid Id { get; set; }

    /// <summary>Proposed display name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Proposed unique category key.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Suggested Document Intelligence prebuilt model identifier, or null when none is suggested.</summary>
    public string? SuggestedModelId { get; set; }

    /// <summary>Number of documents assigned to the proposal.</summary>
    public int AffectedDocumentCount { get; set; }

    /// <summary>Average classification confidence of the affected documents, between 0 and 1, or null when unavailable.</summary>
    public decimal? AverageConfidence { get; set; }

    /// <summary>Existing categories closest to the proposal, ordered by score.</summary>
    public IReadOnlyList<SimilarCategoryDto> SimilarCategories { get; set; } = [];
}
