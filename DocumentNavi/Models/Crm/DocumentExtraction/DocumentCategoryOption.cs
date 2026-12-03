namespace DocumentNavi.Models.Crm;

/// <summary>Minimal document category option used for the category selector.</summary>
public sealed class DocumentCategoryOption
{
    /// <summary>Category identifier.</summary>
    public Guid Id { get; set; }

    /// <summary>Display name of the category.</summary>
    public string Name { get; set; } = string.Empty;
}
