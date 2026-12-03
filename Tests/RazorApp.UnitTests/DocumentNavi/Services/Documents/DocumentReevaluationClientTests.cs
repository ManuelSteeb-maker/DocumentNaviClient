using DocumentNavi.Services.Documents;
using Moq;
using Razor.Cqrs;
using DocumentNavi.Models.Crm;

namespace RazorApp.UnitTests.DocumentNavi.Services.Documents;

/// <summary>Unit tests for <see cref="DocumentReevaluationClient"/> request validation and endpoint dispatch.</summary>
public sealed class DocumentReevaluationClientTests
{
    /// <summary>Verifies single-category reevaluation posts to the expected endpoint with unchanged payload.</summary>
    [Fact]
    public async Task ReevaluateExtractionsAsync_WithValidRequest_CallsExpectedEndpoint()
    {
        var request = new ReevaluateDocumentExtractionsDto
        {
            JobId = Guid.NewGuid(),
            CategoryId = Guid.NewGuid(),
            Trigger = DocumentReevaluationTrigger.Manual,
            BatchSize = 10
        };
        var expected = new ReevaluateDocumentExtractionsJobDto { JobId = Guid.NewGuid() };
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider.Setup(p => p.SendAsync<ReevaluateDocumentExtractionsJobDto?>(
                "api/Documents/extraction/re-evaluate",
                HttpMethod.Post,
                request,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var sut = new DocumentReevaluationClient(provider.Object);

        var result = await sut.ReevaluateExtractionsAsync(request);

        Assert.Same(expected, result);
        provider.VerifyAll();
    }

    /// <summary>Verifies policy reevaluation posts to the policy endpoint with unchanged payload.</summary>
    [Fact]
    public async Task ReevaluateByPolicyAsync_WithValidRequest_CallsExpectedEndpoint()
    {
        var request = new ReevaluatePolicyDocumentExtractionsDto
        {
            JobId = Guid.NewGuid(),
            CategoryIds = [Guid.NewGuid(), Guid.NewGuid()],
            BatchSize = 20
        };
        var expected = new ReevaluateDocumentExtractionsJobDto { JobId = Guid.NewGuid() };
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        provider.Setup(p => p.SendAsync<ReevaluateDocumentExtractionsJobDto?>(
                "api/Documents/extraction/re-evaluate/policy",
                HttpMethod.Post,
                request,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var sut = new DocumentReevaluationClient(provider.Object);

        var result = await sut.ReevaluateByPolicyAsync(request);

        Assert.Same(expected, result);
        provider.VerifyAll();
    }

    /// <summary>Verifies single-category request rejects empty identifiers and out-of-range batch size.</summary>
    [Theory]
    [InlineData(true, false, null)]
    [InlineData(false, true, null)]
    [InlineData(false, false, 0)]
    [InlineData(false, false, IDocumentReevaluationClient.MaxReevaluationBatchSize + 1)]
    public async Task ReevaluateExtractionsAsync_WithInvalidRequest_Throws(bool emptyJobId, bool emptyCategoryId, int? batchSize)
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        var sut = new DocumentReevaluationClient(provider.Object);
        var request = new ReevaluateDocumentExtractionsDto
        {
            JobId = emptyJobId ? Guid.Empty : Guid.NewGuid(),
            CategoryId = emptyCategoryId ? Guid.Empty : Guid.NewGuid(),
            BatchSize = batchSize
        };

        await Assert.ThrowsAnyAsync<ArgumentOutOfRangeException>(() => sut.ReevaluateExtractionsAsync(request));
    }

    /// <summary>Verifies policy request validates category count and forbids empty category ids.</summary>
    [Fact]
    public async Task ReevaluateByPolicyAsync_WithInvalidCategoryList_Throws()
    {
        var provider = new Mock<ICqrsDataProvider>(MockBehavior.Strict);
        var sut = new DocumentReevaluationClient(provider.Object);

        var tooMany = new ReevaluatePolicyDocumentExtractionsDto
        {
            JobId = Guid.NewGuid(),
            CategoryIds = Enumerable.Range(0, IDocumentReevaluationClient.MaxReevaluationCategoryCount + 1)
                .Select(_ => Guid.NewGuid()).ToList()
        };
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => sut.ReevaluateByPolicyAsync(tooMany));

        var containsEmpty = new ReevaluatePolicyDocumentExtractionsDto
        {
            JobId = Guid.NewGuid(),
            CategoryIds = [Guid.NewGuid(), Guid.Empty]
        };
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => sut.ReevaluateByPolicyAsync(containsEmpty));
    }
}
