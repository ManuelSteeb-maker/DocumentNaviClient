using Razor.Cqrs;
using DocumentNavi.Models.Crm;

namespace DocumentNavi.Services.Documents;

/// <summary>Typed contract for queuing bounded document extraction re-evaluation jobs.</summary>
public interface IDocumentReevaluationClient
{
    /// <summary>Default frontend bound for one re-evaluation batch.</summary>
    public const int MaxReevaluationBatchSize = 500;

    /// <summary>Default frontend bound for policy category selection count.</summary>
    public const int MaxReevaluationCategoryCount = 200;

    /// <summary>
    /// Queues bounded background re-evaluation for one category.
    /// </summary>
    /// <param name="request">Validated re-evaluation request.</param>
    /// <param name="cancellationToken">Cancellation token for the request.</param>
    /// <returns>The accepted job descriptor, or null when the backend returns no payload.</returns>
    Task<ReevaluateDocumentExtractionsJobDto?> ReevaluateExtractionsAsync(
        ReevaluateDocumentExtractionsDto request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Queues policy-triggered re-evaluation for explicit categories or bounded auto-selection.
    /// </summary>
    /// <param name="request">Validated policy re-evaluation request.</param>
    /// <param name="cancellationToken">Cancellation token for the request.</param>
    /// <returns>The accepted job descriptor, or null when the backend returns no payload.</returns>
    Task<ReevaluateDocumentExtractionsJobDto?> ReevaluateByPolicyAsync(
        ReevaluatePolicyDocumentExtractionsDto request,
        CancellationToken cancellationToken = default);
}

/// <summary>CQRS-backed implementation of <see cref="IDocumentReevaluationClient"/>.</summary>
public sealed class DocumentReevaluationClient(ICqrsDataProvider cqrsDataProvider) : IDocumentReevaluationClient
{
    /// <inheritdoc />
    public Task<ReevaluateDocumentExtractionsJobDto?> ReevaluateExtractionsAsync(
        ReevaluateDocumentExtractionsDto request,
        CancellationToken cancellationToken = default)
    {
        ValidateSingleCategoryRequest(request);
        return cqrsDataProvider.SendAsync<ReevaluateDocumentExtractionsJobDto?>(
            "api/Documents/extraction/re-evaluate",
            HttpMethod.Post,
            body: request,
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<ReevaluateDocumentExtractionsJobDto?> ReevaluateByPolicyAsync(
        ReevaluatePolicyDocumentExtractionsDto request,
        CancellationToken cancellationToken = default)
    {
        ValidatePolicyRequest(request);
        return cqrsDataProvider.SendAsync<ReevaluateDocumentExtractionsJobDto?>(
            "api/Documents/extraction/re-evaluate/policy",
            HttpMethod.Post,
            body: request,
            cancellationToken: cancellationToken);
    }

    private static void ValidateSingleCategoryRequest(ReevaluateDocumentExtractionsDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.JobId == Guid.Empty)
            throw new ArgumentOutOfRangeException(nameof(request.JobId), "JobId must be a non-empty GUID.");
        if (request.CategoryId == Guid.Empty)
            throw new ArgumentOutOfRangeException(nameof(request.CategoryId), "CategoryId must be a non-empty GUID.");
        ValidateBatchSize(request.BatchSize);
    }

    private static void ValidatePolicyRequest(ReevaluatePolicyDocumentExtractionsDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.JobId == Guid.Empty)
            throw new ArgumentOutOfRangeException(nameof(request.JobId), "JobId must be a non-empty GUID.");

        if (request.CategoryIds is { Count: > 0 })
        {
            if (request.CategoryIds.Any(id => id == Guid.Empty))
                throw new ArgumentOutOfRangeException(nameof(request.CategoryIds), "CategoryIds cannot contain empty GUID values.");
            if (request.CategoryIds.Count > IDocumentReevaluationClient.MaxReevaluationCategoryCount)
                throw new ArgumentOutOfRangeException(nameof(request.CategoryIds),
                    $"CategoryIds cannot exceed {IDocumentReevaluationClient.MaxReevaluationCategoryCount} items.");
        }

        ValidateBatchSize(request.BatchSize);
    }

    private static void ValidateBatchSize(int? batchSize)
    {
        if (!batchSize.HasValue)
            return;
        if (batchSize.Value < 1 || batchSize.Value > IDocumentReevaluationClient.MaxReevaluationBatchSize)
            throw new ArgumentOutOfRangeException(nameof(batchSize),
                $"BatchSize must be between 1 and {IDocumentReevaluationClient.MaxReevaluationBatchSize}.");
    }
}
