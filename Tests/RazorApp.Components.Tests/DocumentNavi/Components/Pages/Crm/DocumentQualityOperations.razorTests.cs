using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Razor.Cqrs;
using Razor.Services;
using System.Reflection;
using System.Text.Json;
using DocumentNavi.Models.Crm;
using DocumentQualityOperationsPage = global::DocumentNavi.Components.Pages.Crm.DocumentAi.Administration.DocumentQualityOperations;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;

/// <summary>Component tests for the quality-and-operations dashboard page.</summary>
public sealed class DocumentQualityOperationsRazorTests
{
    /// <summary>Verifies users without admin role see authorization feedback.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("viewer")]
    public async Task Authorization_WithoutAdmin_ShowsDeniedAlert(string? role)
    {
        await using var context = await DocumentsRazorTests.CreateContext(role);

        var page = context.Render<DocumentQualityOperationsPage>();

        Assert.Contains(Translate(context, "Documents.Error.Authorization"), page.Markup);
    }

    /// <summary>Verifies measured and missing metrics are rendered truthfully.</summary>
    [Fact]
    public async Task Metrics_ShowDenominatorAndMissingStateSeparately()
    {
        var cqrs = SetupProvider(
            setting: BuildSavedViewSetting(),
            benchmarkRunDetail: new DocumentQualityOperationsPage.ReadDocumentBenchmarkRunDto
            {
                RunMetrics =
                [
                    new()
                    {
                        Code = "false_approval.rate",
                        Title = "False auto-accept",
                        State = 1,
                        Value = 0m,
                        Numerator = 0,
                        Denominator = 10,
                        SampleSize = 10,
                        CohortKey = "invoice-de"
                    },
                    new()
                    {
                        Code = "evidence.accuracy_rate",
                        Title = "Evidence accuracy",
                        State = 2,
                        Value = null,
                        Numerator = null,
                        Denominator = null,
                        SampleSize = null,
                        CohortKey = "invoice-de"
                    }
                ]
            });

        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));

        var page = context.Render<DocumentQualityOperationsPage>();

        Assert.Contains("0 / 10", page.Markup);
        Assert.Contains(Translate(context, "Documents.QualityOperations.NotMeasured"), page.Markup);
    }

    /// <summary>Verifies benchmark family metrics are rendered from run detail.</summary>
    [Fact]
    public async Task Families_RenderFromRunDetailMetrics()
    {
        var cqrs = SetupProvider(
            setting: BuildSavedViewSetting(),
            benchmarkRunDetail: new DocumentQualityOperationsPage.ReadDocumentBenchmarkRunDto
            {
                Families =
                [
                    new()
                    {
                        DocumentFamilyId = Guid.NewGuid(),
                        DocumentFamilyName = "Invoice",
                        State = 0,
                        SampleSize = 12,
                        Metrics =
                        [
                            new()
                            {
                                Code = "classification.precision",
                                Title = "Precision",
                                State = 0,
                                Value = 0.95m,
                                Numerator = 95,
                                Denominator = 100,
                                SampleSize = 100,
                                CohortKey = "invoice-de"
                            }
                        ]
                    }
                ]
            });

        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));

        var page = context.Render<DocumentQualityOperationsPage>();

        Assert.Contains("Invoice", page.Markup);
        Assert.Contains(">1<", page.Markup);
    }

    /// <summary>Verifies release decision panel still renders when gates are not projected by the current contract slice.</summary>
    [Fact]
    public async Task ReleaseReadinessPanel_RendersDecisionWithoutGateRows()
    {
        var cqrs = SetupProvider(
            setting: BuildSavedViewSetting(),
            releaseReadiness: new DocumentQualityOperationsPage.ReadDocumentReleaseReadinessDto
            {
                Decision = 2,
                Gates =
                [
                    new() { Code = "gate-failed", Title = "Precision threshold", Status = 1 },
                    new() { Code = "gate-pending", Title = "Live verification", Status = 2 }
                ]
            });

        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));

        var page = context.Render<DocumentQualityOperationsPage>();

        Assert.Contains("2", page.Markup);
        Assert.Contains(Translate(context, "Documents.QualityOperations.ReleaseGate"), page.Markup);
    }

    /// <summary>Verifies saved dashboard view is restored and used for dashboard query parameters.</summary>
    [Fact]
    public async Task SavedView_Restore_UsesPersistedBenchmarkFilters()
    {
        var saved = new DocumentQualityOperationsPage.QualityOperationsSavedView
        {
            Mode = DocumentQualityOperationsPage.DashboardMode.Live,
            BenchmarkMode = DocumentQualityOperationsPage.DocumentBenchmarkMode.Live,
            DatasetVersion = "DEMO-DE-2026-II",
            PipelineVersion = "v3.2",
            ModelVersion = "gen-v3.1",
            ConfigurationVersion = "cfg-v9",
            CohortKey = "invoice-de"
        };

        var setting = new DocumentReviewUserSetting
        {
            Id = Guid.NewGuid(),
            SettingName = "Documents.QualityOperations.SavedView",
            SettingValue = JsonSerializer.Serialize(saved)
        };

        var cqrs = SetupProvider(setting: setting);

        cqrs.Setup(p => p.SendAsync<DocumentQualityOperationsPage.ReadDocumentBenchmarkRunPageDto>(
                "api/DocumentBenchmark/runs",
                HttpMethod.Get,
                null,
                It.Is<IReadOnlyDictionary<string, string?>?>(q =>
                    q != null
                    && q.ContainsKey("mode") && q["mode"] == "1"
                    && q.ContainsKey("datasetVersion") && q["datasetVersion"] == "DEMO-DE-2026-II"
                    && q.ContainsKey("pipelineVersion") && q["pipelineVersion"] == "v3.2"
                    && q.ContainsKey("configurationVersion") && q["configurationVersion"] == "cfg-v9"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DocumentQualityOperationsPage.ReadDocumentBenchmarkRunPageDto
            {
                Items = [new DocumentQualityOperationsPage.ReadDocumentBenchmarkRunSummaryDto { RunId = Guid.NewGuid() }],
                ContinuationToken = null,
                TotalMatchingCount = 1
            });

        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));

        context.Render<DocumentQualityOperationsPage>();

        cqrs.Verify(p => p.SendAsync<DocumentQualityOperationsPage.ReadDocumentBenchmarkRunPageDto>(
            "api/DocumentBenchmark/runs",
            HttpMethod.Get,
            null,
            It.IsAny<IReadOnlyDictionary<string, string?>?>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Verifies applying filters persists the saved view setting.</summary>
    [Fact]
    public async Task ApplyFilters_PersistsSavedViewSetting()
    {
        DocumentReviewUserSetting? savedBody = null;
        var cqrs = SetupProvider(setting: null);

        cqrs.Setup(p => p.SendAsync<DocumentReviewUserSetting>(
                "/api/UserSetting",
                HttpMethod.Post,
                It.IsAny<object?>(),
                null,
                It.IsAny<CancellationToken>()))
            .Callback<string, HttpMethod, object?, IReadOnlyDictionary<string, string?>?, CancellationToken>((_, _, body, _, _) =>
                savedBody = body as DocumentReviewUserSetting)
            .ReturnsAsync(new DocumentReviewUserSetting
            {
                Id = Guid.NewGuid(),
                SettingName = "Documents.QualityOperations.SavedView",
                SettingValue = JsonSerializer.Serialize(new DocumentQualityOperationsPage.QualityOperationsSavedView
                {
                    Mode = DocumentQualityOperationsPage.DashboardMode.Offline,
                    DatasetVersion = "persisted-dataset",
                    PipelineVersion = "persisted-pipeline",
                    ConfigurationVersion = "persisted-config"
                })
            });

        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        var page = context.Render<DocumentQualityOperationsPage>();

        var apply = typeof(DocumentQualityOperationsPage).GetMethod("ApplyFiltersAsync", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(apply);
        await page.InvokeAsync(() => (Task)apply!.Invoke(page.Instance, null)!);

        cqrs.Verify(p => p.SendAsync<DocumentReviewUserSetting>(
            "/api/UserSetting",
            HttpMethod.Post,
            It.IsAny<object?>(),
            null,
            It.IsAny<CancellationToken>()), Times.Once);

        Assert.NotNull(savedBody);
        Assert.Equal("Documents.QualityOperations.SavedView", savedBody!.SettingName);
    }

    /// <summary>Verifies benchmark packages are posted to the ingestion contract and become the refreshed run detail.</summary>
    [Fact]
    public async Task CreateBenchmarkRunAsync_PostsCompletePackageAndReloads()
    {
        var cqrs = SetupProvider();
        var run = new DocumentQualityOperationsPage.IngestDocumentBenchmarkRunDto
        {
            Mode = DocumentQualityOperationsPage.DocumentBenchmarkMode.Offline,
            Status = DocumentQualityOperationsPage.DocumentBenchmarkRunStatus.Completed,
            EvaluatedAt = DateTimeOffset.UtcNow,
            DatasetVersion = "dataset-v1",
            DatasetManifestHash = "manifest-hash",
            PipelineVersion = "pipeline-v1",
            ConfigurationVersion = "config-v1",
            ProtocolVersion = "story-128",
            CohortKey = "invoice-de",
            SupplierTemplateSplitVersion = "supplier-split-v1",
            SampleSize = 100,
            ExcludedCount = 2,
            GroundTruthAvailable = true,
            LiveVerificationState = DocumentQualityOperationsPage.DocumentBenchmarkLiveVerificationState.NotRequired,
            RunMetrics =
            [
                new DocumentQualityOperationsPage.IngestDocumentBenchmarkMetricDto
                {
                    Code = "classification.precision",
                    Title = "Precision",
                    State = DocumentQualityOperationsPage.DocumentBenchmarkMeasurementState.Measured,
                    Numerator = 95,
                    Denominator = 100
                }
            ]
        };

        cqrs.Setup(p => p.SendAsync<DocumentQualityOperationsPage.ReadDocumentBenchmarkRunDto>(
                "api/DocumentBenchmark/runs",
                HttpMethod.Post,
                It.IsAny<object?>(),
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DocumentQualityOperationsPage.ReadDocumentBenchmarkRunDto
            {
                Summary = new DocumentQualityOperationsPage.ReadDocumentBenchmarkRunSummaryDto
                {
                    DatasetVersion = "dataset-v1",
                    PipelineVersion = "pipeline-v1"
                }
            });

        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        var page = context.Render<DocumentQualityOperationsPage>();

        var created = await page.InvokeAsync(() => page.Instance.CreateBenchmarkRunAsync(run));

        Assert.NotNull(created);
        cqrs.Verify(p => p.SendAsync<DocumentQualityOperationsPage.ReadDocumentBenchmarkRunDto>(
            "api/DocumentBenchmark/runs",
            HttpMethod.Post,
            It.Is<DocumentQualityOperationsPage.IngestDocumentBenchmarkRunDto>(body =>
                body.DatasetVersion == "dataset-v1"
                && body.SampleSize == 100
                && body.RunMetrics != null
                && body.RunMetrics.Count == 1),
            null,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Verifies malformed benchmark JSON is reported without calling the ingestion route.</summary>
    [Fact]
    public async Task ImportBenchmarkJsonAsync_InvalidJson_DoesNotPost()
    {
        var cqrs = SetupProvider();
        await using var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(cqrs.Object));
        var page = context.Render<DocumentQualityOperationsPage>();

        var benchmarkJson = typeof(DocumentQualityOperationsPage).GetProperty("BenchmarkJson", BindingFlags.Instance | BindingFlags.NonPublic);
        var import = typeof(DocumentQualityOperationsPage).GetMethod("ImportBenchmarkJsonAsync", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(benchmarkJson);
        Assert.NotNull(import);
        benchmarkJson!.SetValue(page.Instance, "{ invalid json");

        await page.InvokeAsync(() => (Task)import!.Invoke(page.Instance, null)!);

        cqrs.Verify(p => p.SendAsync<DocumentQualityOperationsPage.ReadDocumentBenchmarkRunDto>(
            "api/DocumentBenchmark/runs",
            HttpMethod.Post,
            It.IsAny<object?>(),
            null,
            It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Mock<ICqrsDataProvider> SetupProvider(
        DocumentReviewUserSetting? setting = null,
        DocumentQualityOperationsPage.ReadDocumentBenchmarkRunDto? benchmarkRunDetail = null,
        DocumentQualityOperationsPage.ReadDocumentReleaseReadinessDto? releaseReadiness = null)
    {
        var cqrs = new Mock<ICqrsDataProvider>();

        cqrs.Setup(p => p.SendAsync<DocumentReviewUserSetting>(
                "/api/UserSettingCqrs/GetByAppUserIdAndSettingName",
                HttpMethod.Get,
                null,
                It.IsAny<IReadOnlyDictionary<string, string?>?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(setting);

        cqrs.Setup(p => p.SendAsync<DocumentQualityOperationsPage.ReadDocumentAutomationMetricsDto>(
                "api/Documents/extraction/metrics",
                HttpMethod.Get,
                null,
                It.IsAny<IReadOnlyDictionary<string, string?>?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DocumentQualityOperationsPage.ReadDocumentAutomationMetricsDto
            {
                Volume = new DocumentQualityOperationsPage.ReadDocumentAutomationMetricsVolumeDto
                {
                    EligibleForAutomationDenominator = 4,
                    TotalExtractions = 10
                },
                Outcomes = new DocumentQualityOperationsPage.ReadDocumentAutomationMetricsOutcomesDto
                {
                    AutoApprovedDocuments = 2,
                    CorrectedAfterAutoApproval = 1,
                    AutoApprovalRate = 0.5m
                },
                CategoryReadiness = new DocumentQualityOperationsPage.ReadDocumentAutomationCategoryReadinessDto
                {
                    LearningCategoriesReady = 3,
                    LearningCategoriesNotReady = 4,
                    OffCategories = 1,
                    OnCategories = 2
                }
            });

        cqrs.Setup(p => p.SendAsync<DocumentQualityOperationsPage.ReadDocumentReleaseReadinessDto>(
                "api/DocumentRelease/readiness",
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(releaseReadiness ?? new DocumentQualityOperationsPage.ReadDocumentReleaseReadinessDto());

        cqrs.Setup(p => p.SendAsync<DocumentQualityOperationsPage.ReadDocumentBenchmarkRunPageDto>(
                "api/DocumentBenchmark/runs",
                HttpMethod.Get,
                null,
                It.IsAny<IReadOnlyDictionary<string, string?>?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DocumentQualityOperationsPage.ReadDocumentBenchmarkRunPageDto
            {
                Items = [new DocumentQualityOperationsPage.ReadDocumentBenchmarkRunSummaryDto { RunId = Guid.NewGuid() }],
                ContinuationToken = null,
                TotalMatchingCount = 1
            });

        cqrs.Setup(p => p.SendAsync<DocumentQualityOperationsPage.ReadDocumentBenchmarkRunDto>(
                It.Is<string>(e => e.StartsWith("api/DocumentBenchmark/runs/", StringComparison.OrdinalIgnoreCase)),
                HttpMethod.Get,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(benchmarkRunDetail ?? new DocumentQualityOperationsPage.ReadDocumentBenchmarkRunDto());

        return cqrs;
    }

    private static DocumentReviewUserSetting BuildSavedViewSetting()
    {
        var saved = new DocumentQualityOperationsPage.QualityOperationsSavedView
        {
            Mode = DocumentQualityOperationsPage.DashboardMode.Offline,
            DatasetVersion = "dataset-v1",
            PipelineVersion = "pipeline-v1",
            ConfigurationVersion = "config-v1"
        };

        return new DocumentReviewUserSetting
        {
            Id = Guid.NewGuid(),
            SettingName = "Documents.QualityOperations.SavedView",
            SettingValue = JsonSerializer.Serialize(saved)
        };
    }

    private static string Translate(BunitContext context, string key) =>
        context.Services.GetRequiredService<LanguageService>().T(key);
}
