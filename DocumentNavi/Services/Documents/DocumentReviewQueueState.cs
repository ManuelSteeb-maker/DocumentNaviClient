using Razor.Services;
using System.Net;
using System.Text.Json;
using DocumentNavi.Models.Crm;

namespace DocumentNavi.Services.Documents;

/// <summary>Scoped presentation state for the review menu's pending count.</summary>
public sealed class DocumentReviewQueueState(CurrentUserService currentUser, IHttpClientFactory httpClientFactory)
{
    private const string PendingQueueEndpoint = "api/Documents/review/queue?facet=Pending&page=1&pageSize=20";

    /// <summary>Latest server pending count, or null before it is available.</summary>
    public int? PendingCount { get; private set; }
    /// <summary>Raised after a count changes so mounted navigation can update.</summary>
    public event Action? OnChange;

    /// <summary>Updates the menu count from a queue response already fetched by a review page.</summary>
    public void Update(IEnumerable<KeyValuePair<string, int>> counts)
    {
        var count = counts.FirstOrDefault(c => c.Key.Equals("Pending", StringComparison.OrdinalIgnoreCase)).Value;
        SetPendingCount(count);
    }

    /// <summary>Loads counts through the authenticated HTTP client and keeps unavailable capability distinct from numeric zero.</summary>
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || !currentUser.HasRole("admin"))
        {
            SetPendingCount(null);
            return;
        }

        try
        {
            using var response = await httpClientFactory.CreateClient("AuthenticatedClient").GetAsync(PendingQueueEndpoint, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                SetPendingCount(null);
                return;
            }

            if (!response.IsSuccessStatusCode) return;

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(body)) return;

            var queue = JsonSerializer.Deserialize<DocumentReviewQueueResponse>(body, JsonSerializerOptions.Web);
            if (queue is not null && currentUser.IsAuthenticated && currentUser.HasRole("admin")) Update(queue.FacetCounts);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception) when (!cancellationToken.IsCancellationRequested) { }
    }

    private void SetPendingCount(int? pendingCount)
    {
        if (PendingCount == pendingCount) return;
        PendingCount = pendingCount;
        OnChange?.Invoke();
    }
}
