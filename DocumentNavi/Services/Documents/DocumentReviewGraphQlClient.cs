using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace DocumentNavi.Services.Documents;

/// <summary>Reads document review data through the CRM GraphQL endpoint.</summary>
public interface IDocumentReviewGraphQlClient
{
    /// <summary>Loads the current document review without requesting protected source text.</summary>
    /// <param name="documentId">The source document identifier.</param>
    /// <param name="cancellationToken">Cancels the HTTP request and response parsing.</param>
    /// <returns>The review object, or null when no review is visible.</returns>
    Task<JsonElement?> LoadAsync(Guid documentId, CancellationToken cancellationToken = default);
}

/// <summary>Authenticated HTTP client for the read-only document review GraphQL query.</summary>
public sealed class DocumentReviewGraphQlClient(IHttpClientFactory httpClientFactory) : IDocumentReviewGraphQlClient
{
    private const string Query = """
        query DocumentReview($documentId: UUID!, $includeSourceText: Boolean! = false) {
          documentReview(documentId: $documentId, target: CURRENT) {
            id
            documentId
            rowVersion
            runNumber
            isCurrent
            isAccepted
            approvalStatus
            classificationOutcome
            classificationReasonCode
            financialReadinessStatus
            financialReadinessReasonCodes
            analysisContent @include(if: $includeSourceText)
            pages(skip: 0, take: 25) {
              totalCount
              pageInfo { hasNextPage hasPreviousPage }
              items { pageNumber width height unit }
            }
            fields(
              skip: 0
              take: 25
              where: { parentFieldId: { eq: null } }
              order: [{ sortOrder: ASC }, { id: ASC }]
            ) {
              totalCount
              pageInfo { hasNextPage hasPreviousPage }
              items {
                id
                fieldKey
                labelKey
                group
                path
                parentFieldId
                fieldType
                value
                normalizedValue
                confidence
                isConfirmed
                isEdited
                evidenceKind
                xmlPath
                evidenceInputPaths
                evidenceRule
                regions { pageNumber polygon }
                spans { offset length }
                hints(take: 1) { totalCount items { code severity fieldKey args } }
                children(take: 5, order: [{ sortOrder: ASC }, { id: ASC }]) {
                  totalCount
                  pageInfo { hasNextPage hasPreviousPage }
                  items {
                    id
                    fieldKey
                    path
                    value
                    confidence
                    isConfirmed
                    evidenceKind
                    regions { pageNumber polygon }
                    spans { offset length }
                  }
                }
              }
            }
            hints(take: 10) {
              totalCount
              pageInfo { hasNextPage hasPreviousPage }
              items { code severity fieldKey relatedEntityId args }
            }
          }
        }
        """;

    /// <inheritdoc />
    public async Task<JsonElement?> LoadAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(documentId, Guid.Empty);

        using var request = new HttpRequestMessage(HttpMethod.Post, "graphql")
        {
            Content = JsonContent.Create(new { query = Query, variables = new { documentId, includeSourceText = false } })
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        using var response = await httpClientFactory.CreateClient("AuthenticatedClient").SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var result = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = result.RootElement;
        if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0)
            throw new InvalidOperationException("The document review GraphQL query returned errors.");

        if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object
            || !data.TryGetProperty("documentReview", out var review))
            throw new JsonException("The GraphQL response did not contain data.documentReview.");

        return review.ValueKind == JsonValueKind.Null ? null : review.Clone();
    }
}
