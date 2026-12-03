using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Razor.Cqrs;
using Razor.Grid;
using Razor.Services;
using System.Reflection;
using DocumentNavi.Components.Pages.Crm.DocumentAi;
using DocumentNavi.Models.Crm;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;

/// <summary>Component tests for the dedicated external accounting handoff workflow page.</summary>
public sealed class DocumentAccountingHandoffRazorTests
{
    /// <summary>Verifies admin-only routing metadata for accounting handoff workflow access.</summary>
    [Fact]
    public void Metadata_AdminRouteAndRoleAreConfigured()
    {
        var authorize = typeof(DocumentAccountingHandoff).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorize);
        Assert.Equal("admin", authorize!.Roles);

        var routes = typeof(DocumentAccountingHandoff).GetCustomAttributes<RouteAttribute>().Select(r => r.Template).ToArray();
        Assert.Contains("/crm/documents/accounting-handoff", routes);
    }

    /// <summary>Verifies non-admin users receive denied authorization feedback.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("viewer")]
    public async Task Authorization_WithoutAdmin_ShowsDeniedAlert(string? role)
    {
        await using var context = await DocumentsRazorTests.CreateContext(role);

        var page = context.Render<DocumentAccountingHandoff>();

        Assert.Contains(Translate(context, "Documents.Error.Authorization"), page.Markup);
    }

    /// <summary>Verifies explicit selection and submit triggers the accounting handoff endpoint for selected relationship rows.</summary>
    [Fact]
    public async Task SubmitSelected_UsesAccountingHandoffEndpoint()
    {
        var documentId = Guid.NewGuid();
        var relationshipId = Guid.NewGuid();
        var rowVersion = Guid.NewGuid();
        object? submitBody = null;

        var cqrs = new Mock<ICqrsDataProvider>();
        cqrs.Setup(p => p.SendAsync<GridResponse<DocumentMetadata>>(
                "api/Documents",
                HttpMethod.Get,
                null,
                It.Is<IReadOnlyDictionary<string, string?>>(q => q.ContainsKey("globalFilter") && q["approvalStatus"] == DocumentApprovalStatus.Approved.ToString()),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GridResponse<DocumentMetadata>
            {
                Items = [new DocumentMetadata { Id = documentId, Title = "Approved Doc" }],
                Total = 1,
                TotalPages = 1
            });

        cqrs.Setup(p => p.SendAsync<List<DocumentReview.ReadDocumentRelationshipDto>>(
                $"api/DocumentRelationships/endpoint/{(int)DocumentReview.DocumentRelationshipEndpointKind.Document}/{documentId}",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new DocumentReview.ReadDocumentRelationshipDto
                {
                    Id = relationshipId,
                    Kind = DocumentReview.DocumentRelationshipKind.Settles,
                    Status = DocumentReview.DocumentRelationshipStatus.Confirmed,
                    SourceEntityKind = DocumentReview.DocumentRelationshipEndpointKind.Document,
                    SourceEntityId = documentId,
                    TargetEntityKind = DocumentReview.DocumentRelationshipEndpointKind.Case,
                    TargetEntityId = Guid.NewGuid(),
                    RowVersion = rowVersion,
                    IdempotencyKey = string.Empty,
                    ReviewEvents = []
                }
            ]);

        cqrs.Setup(p => p.SendAsync<DocumentReview.ReadDocumentRelationshipDto>(
                $"api/DocumentRelationships/{relationshipId}/accounting-handoff",
                HttpMethod.Post,
                It.IsAny<object?>(),
                null,
                It.IsAny<CancellationToken>()))
            .Callback<string, HttpMethod, object?, IReadOnlyDictionary<string, string?>?, CancellationToken>((_, _, body, _, _) => submitBody = body)
            .ReturnsAsync(new DocumentReview.ReadDocumentRelationshipDto
            {
                Id = relationshipId,
                Kind = DocumentReview.DocumentRelationshipKind.Settles,
                Status = DocumentReview.DocumentRelationshipStatus.HandoffPending,
                SourceEntityKind = DocumentReview.DocumentRelationshipEndpointKind.Document,
                SourceEntityId = documentId,
                TargetEntityKind = DocumentReview.DocumentRelationshipEndpointKind.Case,
                TargetEntityId = Guid.NewGuid(),
                RowVersion = Guid.NewGuid(),
                ReviewEvents = []
            });

        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        var page = context.Render<DocumentAccountingHandoff>();

        typeof(DocumentAccountingHandoff).GetField("hasAccountingHandoffPermission", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(page.Instance, true);

        var setSearch = typeof(DocumentAccountingHandoff).GetMethod("OnSearchChanged", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)setSearch.Invoke(page.Instance, ["approved"])!);

        var search = typeof(DocumentAccountingHandoff).GetMethod("SearchAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)search.Invoke(page.Instance, null)!);

        var toggle = typeof(DocumentAccountingHandoff).GetMethod("ToggleSelection", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => toggle.Invoke(page.Instance, [relationshipId, true]));

        var submit = typeof(DocumentAccountingHandoff).GetMethod("SubmitSelectedAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)submit.Invoke(page.Instance, null)!);

        cqrs.Verify(p => p.SendAsync<DocumentReview.ReadDocumentRelationshipDto>(
            $"api/DocumentRelationships/{relationshipId}/accounting-handoff",
            HttpMethod.Post,
            It.IsAny<object?>(),
            null,
            It.IsAny<CancellationToken>()), Times.Never);

        typeof(DocumentAccountingHandoff).GetMethod("ConfirmExecutionChanged", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(page.Instance, [true]);

        await page.InvokeAsync(() => (Task)submit.Invoke(page.Instance, null)!);

        cqrs.Verify(p => p.SendAsync<DocumentReview.ReadDocumentRelationshipDto>(
            $"api/DocumentRelationships/{relationshipId}/accounting-handoff",
            HttpMethod.Post,
            It.IsAny<object?>(),
            null,
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);

        Assert.NotNull(submitBody);
    }

    private static string Translate(BunitContext context, string key) =>
        context.Services.GetRequiredService<LanguageService>().T(key);
}
