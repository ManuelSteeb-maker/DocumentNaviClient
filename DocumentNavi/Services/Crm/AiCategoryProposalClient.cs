using Razor.Cqrs;
using DocumentNavi.Models.Crm;

namespace DocumentNavi.Services.Crm;

/// <summary>Typed contract for listing and resolving AI-proposed document categories.</summary>
public interface IAiCategoryProposalClient
{
    /// <summary>Loads all open AI category proposals.</summary>
    /// <param name="cancellationToken">Cancellation token for the request.</param>
    /// <returns>The open proposals, ordered by the backend.</returns>
    Task<IReadOnlyList<AiCategoryProposalDto>> GetOpenProposalsAsync(CancellationToken cancellationToken = default);

    /// <summary>Resolves a proposal with accept, merge or discard.</summary>
    /// <param name="request">The resolve request built from the admin decision.</param>
    /// <param name="cancellationToken">Cancellation token for the request.</param>
    /// <returns>The result of the resolve command.</returns>
    Task<ResolveAiCategoryProposalResultDto?> ResolveAsync(ResolveAiCategoryProposalDto request, CancellationToken cancellationToken = default);

    /// <summary>Loads the prebuilt Document Intelligence models available for selection.</summary>
    /// <param name="cancellationToken">Cancellation token for the request.</param>
    /// <returns>The prebuilt models, or an empty list when none exist.</returns>
    Task<IReadOnlyList<ReadPrebuiltDocumentModelDto>> GetPrebuiltModelsAsync(CancellationToken cancellationToken = default);
}

/// <summary>CQRS-backed implementation of <see cref="IAiCategoryProposalClient"/>.</summary>
public sealed class AiCategoryProposalClient(ICqrsDataProvider cqrsDataProvider) : IAiCategoryProposalClient
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<AiCategoryProposalDto>> GetOpenProposalsAsync(CancellationToken cancellationToken = default)
    {
        var proposals = await cqrsDataProvider.SendAsync<List<AiCategoryProposalDto>>(
            "api/DocumentCategory/ai-proposals", HttpMethod.Get, cancellationToken: cancellationToken);
        Console.WriteLine("Test");
        return proposals ?? [];
    }

    /// <inheritdoc />
    public Task<ResolveAiCategoryProposalResultDto?> ResolveAsync(ResolveAiCategoryProposalDto request, CancellationToken cancellationToken = default) =>
        cqrsDataProvider.SendAsync<ResolveAiCategoryProposalResultDto?>(
            "api/DocumentCategory/ai-proposals/resolve", HttpMethod.Post, body: request, cancellationToken: cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReadPrebuiltDocumentModelDto>> GetPrebuiltModelsAsync(CancellationToken cancellationToken = default)
    {
        var page = await cqrsDataProvider.SendAsync<Razor.Grid.GridResponse<ReadPrebuiltDocumentModelDto>>(
            "api/PrebuiltDocumentModel?page=1&pageSize=1000", HttpMethod.Get, cancellationToken: cancellationToken);
        return page?.Items ?? [];
    }
}
