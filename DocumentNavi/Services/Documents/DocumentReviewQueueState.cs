using Razor.Services;
using Razor.Http;
using System.Net;
using System.Text.Json;
using DocumentNavi.Models.Crm;

namespace DocumentNavi.Services.Documents;

/// <summary>Scoped presentation state for the review menu's pending count.</summary>
public sealed class DocumentReviewQueueState(CurrentUserService currentUser, UserAuthenticatedHttpClient httpClient, ILogger<DocumentReviewQueueState> logger)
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
        var authorizationVersion = currentUser.AuthorizationVersion;
        try
        {
            var allowed = currentUser.IsAuthenticated && await currentUser.IsInRole("admin", cancellationToken);
            if (cancellationToken.IsCancellationRequested || authorizationVersion != currentUser.AuthorizationVersion)
                return;
            if (!allowed)
            {
                SetPendingCount(null);
                return;
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, PendingQueueEndpoint);
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                if (authorizationVersion == currentUser.AuthorizationVersion) SetPendingCount(null);
                return;
            }

            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(body)) return;

            var queue = JsonSerializer.Deserialize<DocumentReviewQueueResponse>(body, JsonSerializerOptions.Web);
            if (queue is not null && currentUser.IsAuthenticated && await currentUser.IsInRole("admin", cancellationToken)
                && !cancellationToken.IsCancellationRequested && authorizationVersion == currentUser.AuthorizationVersion)
                Update(queue.FacetCounts);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or UnauthorizedAccessException or InvalidOperationException)
        {
            logger.LogWarning(ex, "Could not refresh the document review queue count.");
            if (authorizationVersion == currentUser.AuthorizationVersion) SetPendingCount(null);
        }
    }

    private void SetPendingCount(int? pendingCount)
    {
        if (PendingCount == pendingCount) return;
        PendingCount = pendingCount;
        OnChange?.Invoke();
    }
}
