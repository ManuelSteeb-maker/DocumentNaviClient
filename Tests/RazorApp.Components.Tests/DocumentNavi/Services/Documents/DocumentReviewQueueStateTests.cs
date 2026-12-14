using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Razor.Http;
using Razor.Services;
using System.Net;
using System.Text;
using DocumentNavi.Services.Documents;

namespace RazorApp.Components.Tests.DocumentNavi.Services.Documents;

/// <summary>Regression coverage for unavailable versus available review queue count behavior.</summary>
public sealed class DocumentReviewQueueStateTests
{
    /// <summary>404 queue capability keeps pending count unavailable instead of fabricating zero.</summary>
    [Fact]
    public async Task RefreshAsync_WhenQueueEndpointNotFound_KeepsPendingCountUnavailable()
    {
        await using var context = await global::RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm.DocumentsRazorTests.CreateContext("admin", services =>
        {
            services.AddSingleton<IHttpClientFactory>(new FixedClientFactory(new HttpClient(new StaticResponseHandler(request =>
            {
                if (request.RequestUri?.AbsolutePath.EndsWith("/api/CurrentUserAuthorization/check-permission", StringComparison.OrdinalIgnoreCase) == true)
                {
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("{\"isAuthorized\":true}", Encoding.UTF8, "application/json")
                    };
                }

                return new HttpResponseMessage(HttpStatusCode.NotFound)
                {
                    Content = new StringContent(string.Empty, Encoding.UTF8, "application/json")
                };
            }))));
        });

        var state = CreateState(context.Services);

        state.Update([new KeyValuePair<string, int>("Pending", 7)]);

        await state.RefreshAsync();

        Assert.Null(state.PendingCount);
    }

    /// <summary>An empty successful queue response does not throw or fabricate a pending count.</summary>
    [Fact]
    public async Task RefreshAsync_WhenQueueEndpointReturnsEmptyBody_KeepsPendingCountUnavailable()
    {
        await using var context = await global::RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm.DocumentsRazorTests.CreateContext("admin", services =>
        {
            services.AddSingleton<IHttpClientFactory>(new FixedClientFactory(new HttpClient(new StaticResponseHandler(request =>
            {
                if (request.RequestUri?.AbsolutePath.EndsWith("/api/CurrentUserAuthorization/check-permission", StringComparison.OrdinalIgnoreCase) == true)
                {
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("{\"isAuthorized\":true}", Encoding.UTF8, "application/json")
                    };
                }

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(string.Empty, Encoding.UTF8, "application/json")
                };
            }))));
        });

        var state = CreateState(context.Services);

        await state.RefreshAsync();

        Assert.Null(state.PendingCount);
    }

    /// <summary>Successful queue response still updates pending count from facet values.</summary>
    [Fact]
    public async Task RefreshAsync_WhenQueueEndpointReturnsCounts_UpdatesPendingCount()
    {
        const string payload = """
            {
              "items": { "items": [], "total": 0, "totalPages": 0 },
              "facetCounts": { "Pending": 4 }
            }
            """;
        string? authorization = null;

        await using var context = await global::RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm.DocumentsRazorTests.CreateContext("admin", services =>
        {
            services.AddSingleton<IHttpClientFactory>(new FixedClientFactory(new HttpClient(new StaticResponseHandler(request =>
            {
                if (request.RequestUri?.AbsolutePath.EndsWith("/api/CurrentUserAuthorization/check-permission", StringComparison.OrdinalIgnoreCase) == true)
                {
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("{\"isAuthorized\":true}", Encoding.UTF8, "application/json")
                    };
                }

                authorization = request.Headers.Authorization?.ToString();
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(payload, Encoding.UTF8, "application/json")
                };
            }))));
        });

        var state = CreateState(context.Services);

        await state.RefreshAsync();

        Assert.Equal(4, state.PendingCount);
        Assert.Equal("Bearer session-token", authorization);
    }

    private static DocumentReviewQueueState CreateState(IServiceProvider services)
    {
        var user = services.GetRequiredService<CurrentUserService>();
        var transport = services.GetRequiredService<IHttpClientFactory>().CreateClient("AuthenticatedClient");
        return new DocumentReviewQueueState(user, new UserAuthenticatedHttpClient(transport, user, new TestTokenProvider()),
            services.GetRequiredService<ILogger<DocumentReviewQueueState>>());
    }

    private sealed class TestTokenProvider : IUserAccessTokenProvider
    {
        public Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default) => Task.FromResult<string?>("session-token");
    }

    private sealed class FixedClientFactory : IHttpClientFactory
    {
        private readonly HttpClient client;

        public FixedClientFactory(HttpClient client)
        {
            this.client = client;
            this.client.BaseAddress ??= new Uri("https://localhost/");
        }

        public HttpClient CreateClient(string name) => client;
    }

    private sealed class StaticResponseHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(request.RequestUri?.AbsolutePath == "/api/CurrentUserAuthorization/check-role"
                ? new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = System.Net.Http.Json.JsonContent.Create(new CurrentUserAuthorizationCheckResultDto(true))
                }
                : responseFactory(request));
    }
}
