namespace DocumentNavi.Services.Documents;

/// <summary>
/// Represents review data for a document extraction operation.
/// </summary>
/// <param name="RowVersion">Optional row version value used for optimistic concurrency.</param>
public sealed record ReviewDocumentExtractionDto(Guid? RowVersion = null);