using DocumentNavi.Models.Crm.DocumentExtraction;

namespace DocumentNavi.Models.Crm;

/// <summary>Single row type for the extraction tree; exactly one payload is set according to <see cref="Kind"/>.</summary>
public sealed class ExtractionTreeNode
{
    /// <summary>Stable key, unique across levels.</summary>
    public required string Key { get; init; }

    /// <summary>Level of this node.</summary>
    public required ExtractionNodeKind Kind { get; init; }

    /// <summary>Category payload when <see cref="Kind"/> is Category.</summary>
    public ReadDocumentCategoryGroupDto? Category { get; init; }

    /// <summary>Document payload when <see cref="Kind"/> is Document.</summary>
    public ReadDocumentExtractionListDto? Document { get; init; }

    /// <summary>Field payload when <see cref="Kind"/> is Field.</summary>
    public ReadDocumentExtractedFieldDto? Field { get; init; }

    /// <summary>Creates a category row.</summary>
    /// <param name="category">The category aggregate.</param>
    /// <returns>The tree node.</returns>
    public static ExtractionTreeNode ForCategory(ReadDocumentCategoryGroupDto category) =>
        new() { Key = $"c:{category.CategoryId?.ToString() ?? UnclassifiedKey}", Kind = ExtractionNodeKind.Category, Category = category };

    /// <summary>Creates a document row under a category.</summary>
    /// <param name="document">The document extraction.</param>
    /// <param name="parentKey">Key of the owning category.</param>
    /// <returns>The tree node.</returns>
    public static ExtractionTreeNode ForDocument(ReadDocumentExtractionListDto document, string parentKey) =>
        new() { Key = $"{parentKey}|d:{document.DocumentId}", Kind = ExtractionNodeKind.Document, Document = document };

    /// <summary>Creates a field row under a document.</summary>
    /// <param name="field">The extracted field.</param>
    /// <param name="parentKey">Key of the owning document row.</param>
    /// <returns>The tree node.</returns>
    public static ExtractionTreeNode ForField(ReadDocumentExtractedFieldDto field, string parentKey) =>
        new() { Key = $"{parentKey}|f:{field.Id}", Kind = ExtractionNodeKind.Field, Field = field };

    private const string UnclassifiedKey = "unclassified";
}
