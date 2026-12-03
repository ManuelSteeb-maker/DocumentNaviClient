namespace DocumentNavi.Models.Crm;

/// <summary>A category that is similar to an AI proposal, with its similarity score between 0 and 1.</summary>
public sealed class SimilarCategoryDto
{
    /// <summary>Identifier of the existing category.</summary>
    public Guid Id { get; set; }

    /// <summary>Display name of the existing category.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Similarity score between 0 and 1.</summary>
    public decimal Score { get; set; }
}
