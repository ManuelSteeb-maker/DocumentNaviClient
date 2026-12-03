using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Razor.Cqrs;
using Razor.Services;
using System.Reflection;
using DocumentNavi.Models.Crm;
using DocumentReleasedDataPage = global::DocumentNavi.Components.Pages.Crm.DocumentAi.DocumentReleasedData;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;

/// <summary>Component tests for the released-data workspace page.</summary>
public sealed class DocumentReleasedDataRazorTests
{
    /// <summary>Verifies users without admin role see authorization feedback.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("viewer")]
    public async Task Authorization_WithoutAdmin_ShowsDeniedAlert(string? role)
    {
        await using var context = await DocumentsRazorTests.CreateContext(role);

        var page = context.Render<DocumentReleasedDataPage>();

        Assert.Contains(Translate(context, "Documents.Error.Authorization"), page.Markup);
    }

    /// <summary>Verifies admins see the capability-unavailable state for cross-document released-data search contracts.</summary>
    [Fact]
    public async Task Render_Admin_ShowsCapabilityUnavailableState()
    {
        await using var context = await DocumentsRazorTests.CreateContext("admin");

        var page = context.Render<DocumentReleasedDataPage>();

        Assert.Contains(Translate(context, "Documents.Workspace.CapabilityUnavailable"), page.Markup);
        Assert.Contains(Translate(context, "Documents.ReleasedData.Description"), page.Markup);
    }

    /// <summary>Verifies accepted lookup requests the accepted extraction target contract.</summary>
    [Fact]
    public async Task AcceptedLookup_UsesAcceptedTargetEndpoint()
    {
        var documentId = Guid.NewGuid();
        var cqrs = new Mock<ICqrsDataProvider>();
        cqrs.Setup(p => p.SendAsync<ReadDocumentExtractionDto>(
                It.Is<string>(e => e == $"api/Documents/{documentId}/extraction?target=Accepted"),
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadDocumentExtractionDto
            {
                DocumentId = documentId,
                RunNumber = 4,
                ApprovalStatus = DocumentApprovalStatus.Approved,
                Provider = "test-provider",
                ModelId = "test-model",
                SourceContentVersion = "v1"
            });

        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        var page = context.Render<DocumentReleasedDataPage>();
        var instance = page.Instance;

        var lookup = typeof(DocumentReleasedDataPage).GetMethod("OnAcceptedDocumentIdChanged", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(lookup);

        await page.InvokeAsync(() => (Task)lookup!.Invoke(instance, [documentId.ToString("D")])!);

        cqrs.Verify(p => p.SendAsync<ReadDocumentExtractionDto>(
            $"api/Documents/{documentId}/extraction?target=Accepted",
            HttpMethod.Get,
            null,
            null,
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.Contains("4", page.Markup);
        Assert.Contains($"/crm/documents/optional-workflow/{documentId}", page.Markup);
    }

    private static string Translate(BunitContext context, string key) =>
        context.Services.GetRequiredService<LanguageService>().T(key);
}
