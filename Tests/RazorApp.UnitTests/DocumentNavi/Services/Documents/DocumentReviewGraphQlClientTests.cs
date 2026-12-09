using DocumentNavi.Services.Documents;
using Microsoft.JSInterop;
using Moq;
using Razor.Http;
using Razor.Services;
using System.Net;
using System.Security.Claims;
using System.Text.Json;

namespace RazorApp.UnitTests.DocumentNavi.Services.Documents;

/// <summary>Tests the GraphQL document review request and response contract.</summary>
public sealed class DocumentReviewGraphQlClientTests
{
    [Fact]
    public async Task LoadAsync_PostsReviewQueryAndReturnsClonedReviewJson()
    {
        var documentId = Guid.NewGuid();
        HttpRequestMessage? capturedRequest = null;
        string? capturedBody = null;
        string? capturedContentType = null;
        var handler = new StubHttpMessageHandler(async (request, _) =>
        {
            capturedRequest = request;
            capturedBody = await request.Content!.ReadAsStringAsync();
            capturedContentType = request.Content.Headers.ContentType?.MediaType;
            return JsonResponse("""{"data":{"documentReview":{"id":"d2a4e7a9-5726-44d1-9465-7dbb2a954fb5","documentId":"f0b887b9-84d0-41d7-87a3-e6ceaf40d414","fields":{"totalCount":1,"items":[{"fieldKey":"InvoiceNumber","value":"INV-42"}]}}}}""");
        });
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://crm.example/api/") };
        using var authenticatedClient = CreateAuthenticatedClient(httpClient);
        var client = new DocumentReviewGraphQlClient(authenticatedClient);

        var review = await client.LoadAsync(documentId);

        Assert.NotNull(review);
        Assert.Equal("INV-42", review.Value.GetProperty("fields").GetProperty("items")[0].GetProperty("value").GetString());
        Assert.NotNull(capturedRequest);
        Assert.Equal(HttpMethod.Post, capturedRequest!.Method);
        Assert.Equal(new Uri("https://crm.example/api/graphql"), capturedRequest.RequestUri);
        Assert.Equal("Bearer", capturedRequest.Headers.Authorization?.Scheme);
        Assert.Equal("session-token", capturedRequest.Headers.Authorization?.Parameter);
        Assert.Contains(capturedRequest.Headers.Accept, header => header.MediaType == "application/json");
        Assert.Equal("application/json", capturedContentType);

        using var requestJson = JsonDocument.Parse(capturedBody!);
        var requestRoot = requestJson.RootElement;
        Assert.Contains("documentReview(documentId: $documentId, target: CURRENT)", requestRoot.GetProperty("query").GetString());
        Assert.Equal(documentId, requestRoot.GetProperty("variables").GetProperty("documentId").GetGuid());
        Assert.False(requestRoot.GetProperty("variables").GetProperty("includeSourceText").GetBoolean());
        Assert.Contains("analysisContent @include(if: $includeSourceText)", requestRoot.GetProperty("query").GetString());
    }

    [Fact]
    public async Task LoadAsync_ThrowsWhenGraphQlResponseContainsErrors()
    {
        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(JsonResponse("""{"data":{"documentReview":null},"errors":[{"message":"query failed"}]}""")));
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://crm.example/") };
        using var authenticatedClient = CreateAuthenticatedClient(httpClient);
        var client = new DocumentReviewGraphQlClient(authenticatedClient);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => client.LoadAsync(Guid.NewGuid()));

        Assert.Equal("The document review GraphQL query returned errors.", exception.Message);
    }

    [Fact]
    public async Task LoadAsync_ReturnsNullWhenNoReviewIsVisible()
    {
        var handler = new StubHttpMessageHandler((_, _) => Task.FromResult(JsonResponse("""{"data":{"documentReview":null}}""")));
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://crm.example/") };
        using var authenticatedClient = CreateAuthenticatedClient(httpClient);
        var client = new DocumentReviewGraphQlClient(authenticatedClient);

        var review = await client.LoadAsync(Guid.NewGuid());

        Assert.Null(review);
    }

    private static UserAuthenticatedHttpClient CreateAuthenticatedClient(HttpClient httpClient)
    {
        var user = new CurrentUserService(Mock.Of<IJSRuntime>());
        user.SetPrincipal(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "alice")], "test")));
        var provider = new Mock<IUserAccessTokenProvider>();
        provider.Setup(p => p.GetAccessTokenAsync(It.IsAny<CancellationToken>())).ReturnsAsync("session-token");
        return new UserAuthenticatedHttpClient(httpClient, user, provider.Object);
    }

    private static HttpResponseMessage JsonResponse(string json) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
    };

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> sendAsync) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => sendAsync(request, cancellationToken);
    }
}
