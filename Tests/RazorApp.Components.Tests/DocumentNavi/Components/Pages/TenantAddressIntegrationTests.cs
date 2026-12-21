using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Razor.Configuration;
using Razor.Http;
using Razor.Services;
using RazorApp.Components.Tests.Support;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages;

/// <summary>Verifies the application's registration and tenant address integration.</summary>
public class TenantAddressIntegrationTests
{
    /// <summary>Tenant creation requires a complete address and submits all entered addresses.</summary>
    [Fact]
    public async Task Registration_RequiresAndSubmitsTenantAddresses()
    {
        var posts = 0;
        JsonDocument? body = null;
        await using var context = CreateContext(async request =>
        {
            if (request.Method == HttpMethod.Get)
                return JsonResponse(new { multiTenantEnabled = true, registrationMode = "CreateTenant" });
            posts++;
            body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            return JsonResponse(new { userId = Guid.NewGuid(), tenantId = Guid.NewGuid(), isTenantOwner = true });
        });
        var page = context.Render<global::DocumentNavi.Components.Pages.Register>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("input[name='tenantName']")));
        page.Find("input[name='username']").Change("alice");
        page.Find("input[name='password']").Change("password");
        page.Find("input[name='email']").Change("alice@example.test");
        page.Find("input[name='tenantName']").Change("Acme");
        page.Find("form").Submit();
        Assert.Equal(0, posts);
        Assert.Contains("Auth.RequiredFields", page.Markup);

        FillAddress(page, 0, "First Street");
        page.Find("button[name='add-address']").Click();
        FillAddress(page, 1, "Second Street");
        page.Find("form").Submit();
        page.WaitForAssertion(() => Assert.Contains("Auth.RegisterSuccess", page.Markup));
        Assert.Equal(1, posts);
        Assert.NotNull(body);
        using (body)
        {
            var addresses = body.RootElement.GetProperty("addresses").EnumerateArray().ToArray();
            Assert.Equal(2, addresses.Length);
            Assert.Equal("First Street", addresses[0].GetProperty("street").GetString());
            Assert.Equal("Second Street", addresses[1].GetProperty("street").GetString());
            Assert.Equal("12345", addresses[1].GetProperty("zipCode").GetString());
            Assert.Equal("Berlin", addresses[1].GetProperty("city").GetString());
            Assert.Equal("DE", addresses[1].GetProperty("country").GetString());
        }
    }

    /// <summary>Settings withhold the editor while anonymous and load it after authentication.</summary>
    [Fact]
    public async Task UserSettings_OnlyLoadsAddressesForAuthenticatedUser()
    {
        var requests = 0;
        await using var context = CreateContext(request =>
        {
            requests++;
            Assert.Equal("/api/TenantAddresses", request.RequestUri!.AbsolutePath);
            return Task.FromResult(JsonResponse(new[] { new { id = Guid.NewGuid(), street = requests == 1 ? "Main Street" : "Other Street", zipCode = "12345", city = "Berlin", country = "DE" } }));
        });
        var page = context.Render<global::DocumentNavi.Components.Pages.UserSettings>();
        Assert.Contains("TenantAddresses.AuthenticationRequired", page.Markup);
        Assert.Equal(0, requests);
        var user = context.Services.GetRequiredService<CurrentUserService>();
        await page.InvokeAsync(() => user.SetPrincipal(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "owner")], "test"))));
        page.WaitForAssertion(() => Assert.Contains("Main Street", page.Markup));
        Assert.Equal(1, requests);
        Assert.NotEmpty(page.FindAll("button[name^='save-address-']"));

        await page.InvokeAsync(() => user.SetPrincipal(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "other")], "test"))));
        page.WaitForAssertion(() => Assert.Contains("Other Street", page.Markup));
        Assert.DoesNotContain("Main Street", page.Markup);
        Assert.Equal(2, requests);

        await page.InvokeAsync(() => user.LogoutAsync());
        page.WaitForAssertion(() => Assert.Contains("TenantAddresses.AuthenticationRequired", page.Markup));
        Assert.Empty(page.FindAll("input"));
    }

    /// <summary>The backend's owner-only authorization denial is shown in settings.</summary>
    [Fact]
    public async Task UserSettings_NonOwnerSeesAccessDenied()
    {
        await using var context = CreateContext(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden)));
        context.Services.GetRequiredService<CurrentUserService>().SetPrincipal(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "member")], "test")));
        var page = context.Render<global::DocumentNavi.Components.Pages.UserSettings>();
        page.WaitForAssertion(() => Assert.Contains("TenantAddresses.AccessDenied", page.Markup));
        Assert.Empty(page.FindAll("input"));
    }

    /// <summary>Tenant owners can add, update and delete addresses without deleting the last one.</summary>
    [Fact]
    public async Task UserSettings_OwnerCanManageAddresses()
    {
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var methods = new List<HttpMethod>();
        await using var context = CreateContext(async request =>
        {
            methods.Add(request.Method);
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            if (request.Method == HttpMethod.Get)
                return JsonResponse(new[] { new { id = firstId, street = "First Street", zipCode = "12345", city = "Berlin", country = "DE" } });
            if (request.Method == HttpMethod.Delete)
            {
                Assert.EndsWith(firstId.ToString(), request.RequestUri!.AbsolutePath);
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }
            var address = await request.Content!.ReadFromJsonAsync<TenantAddressRequest>();
            Assert.NotNull(address);
            var id = request.Method == HttpMethod.Post ? secondId : firstId;
            Assert.Equal(request.Method == HttpMethod.Post ? "Second Street" : "Updated Street", address.Street);
            Assert.Equal(request.Method == HttpMethod.Post ? "10117" : "12345", address.ZipCode);
            Assert.Equal("Berlin", address.City);
            Assert.Equal("DE", address.Country);
            if (request.Method == HttpMethod.Put)
                Assert.EndsWith(firstId.ToString(), request.RequestUri!.AbsolutePath);
            return JsonResponse(new { id, address.Street, address.ZipCode, address.City, address.Country });
        });
        context.Services.GetRequiredService<CurrentUserService>().SetPrincipal(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "owner")], "test")));
        var page = context.Render<global::DocumentNavi.Components.Pages.UserSettings>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll($"input#tenant-street-{firstId}")));
        Assert.Empty(page.FindAll("button[name^='delete-address-']"));
        page.Find("input#tenant-new-street").Change("Second Street");
        page.Find("input#tenant-new-zip").Change("10117");
        page.Find("input#tenant-new-city").Change("Berlin");
        page.Find("input#tenant-new-country").Change("DE");
        page.Find("button[name='add-address']").Click();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll($"input#tenant-street-{secondId}")));
        page.Find($"input#tenant-street-{firstId}").Change("Updated Street");
        page.Find($"button[name='save-address-{firstId}']").Click();
        page.WaitForAssertion(() => Assert.Contains("TenantAddresses.Saved", page.Markup));
        page.Find($"button[name='delete-address-{firstId}']").Click();
        page.Find($"button[name='confirm-delete-{firstId}']").Click();
        page.WaitForAssertion(() => Assert.Contains("TenantAddresses.Deleted", page.Markup));
        Assert.Empty(page.FindAll($"input#tenant-street-{firstId}"));
        Assert.Empty(page.FindAll("button[name^='delete-address-']"));
        Assert.Equal(new[] { HttpMethod.Get, HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete }, methods);
    }

    private static void FillAddress(IRenderedComponent<global::DocumentNavi.Components.Pages.Register> page, int index, string street)
    {
        page.Find($"input[name='street-{index}']").Change(street);
        page.Find($"input[name='zipCode-{index}']").Change("12345");
        page.Find($"input[name='city-{index}']").Change("Berlin");
        page.Find($"input[name='country-{index}']").Change("DE");
    }

    private static BunitContext CreateContext(Func<HttpRequestMessage, Task<HttpResponseMessage>> handler)
    {
        var context = new BunitContext();
        context.Services.AddLogging();
        context.Services.AddHttpClient();
        context.Services.AddSingleton<MissingTranslationRecorder>();
        context.Services.AddSingleton(sp => new LanguageService(new HttpClient(), sp.GetRequiredService<ILogger<LanguageService>>(), sp.GetRequiredService<MissingTranslationRecorder>(), true));
        TestAuthorizationBackend.Register(context.Services);
        context.Services.AddScoped<CurrentUserService>();
        context.Services.AddScoped(sp => new AuthenticationService(
            new HttpClient(new TestHandler(handler)) { BaseAddress = new Uri("https://api.example.test/") },
            sp.GetRequiredService<CurrentUserService>(), Options.Create(new AuthOptions()),
            sp.GetRequiredService<ILogger<AuthenticationService>>(), Mock.Of<IWebHostEnvironment>()));
        context.Services.AddScoped(sp => new TenantAddressService(new UserAuthenticatedHttpClient(
            new HttpClient(new TestHandler(handler)) { BaseAddress = new Uri("https://api.example.test/") },
            sp.GetRequiredService<CurrentUserService>(), sp.GetRequiredService<IUserAccessTokenProvider>())));
        return context;
    }

    private static HttpResponseMessage JsonResponse<T>(T value) => new(HttpStatusCode.OK) { Content = JsonContent.Create(value) };

    private sealed class TestHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => handler(request);
    }
}
