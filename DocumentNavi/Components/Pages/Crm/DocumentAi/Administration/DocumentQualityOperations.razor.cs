using Microsoft.AspNetCore.Components;
using Razor.Cqrs;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using DocumentNavi.Models.Crm;

namespace DocumentNavi.Components.Pages.Crm.DocumentAi.Administration;

/// <summary>Core workspace destination for quality and operations metrics.</summary>
public partial class DocumentQualityOperations
{
    private const string SavedViewSettingName = "Documents.QualityOperations.SavedView";
    private static readonly JsonSerializerOptions SavedViewJsonOptions = new(JsonSerializerDefaults.Web);

    private bool canAccessQualityOperations;
    private bool loadingDashboard;
    private bool loadingSettings;
    private bool restoringSavedView;
    private bool ingestingBenchmark;
    private string? dashboardErrorKey;
    private string? benchmarkIngestErrorKey;
    private Guid savedViewSettingId;
    private string benchmarkJson = string.Empty;

    /// <summary>Indicates whether a benchmark package is currently being persisted.</summary>
    private bool IsIngestingBenchmark => ingestingBenchmark;

    /// <summary>Externally produced benchmark JSON package.</summary>
    private string BenchmarkJson
    {
        get => benchmarkJson;
        set => benchmarkJson = value;
    }

    /// <summary>Localized benchmark import error key, when present.</summary>
    private string? BenchmarkIngestErrorKey => benchmarkIngestErrorKey;

    /// <summary>Persists an externally produced benchmark run package.</summary>
    public async Task<ReadDocumentBenchmarkRunDto?> CreateBenchmarkRunAsync(IngestDocumentBenchmarkRunDto run)
    {
        ArgumentNullException.ThrowIfNull(run);
        benchmarkIngestErrorKey = null;
        ingestingBenchmark = true;
        try
        {
            var created = await CqrsDataProvider.SendAsync<ReadDocumentBenchmarkRunDto>(
                "api/DocumentBenchmark/runs",
                HttpMethod.Post,
                run,
                null,
                CancellationToken.None);

            await LoadBenchmarkRunsAsync();
            return created;
        }
        catch
        {
            benchmarkIngestErrorKey = "Documents.QualityOperations.Benchmark.ImportFailed";
            return null;
        }
        finally
        {
            ingestingBenchmark = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>Parses and imports the benchmark JSON package entered in the page.</summary>
    private async Task ImportBenchmarkJsonAsync()
    {
        benchmarkIngestErrorKey = null;
        if (string.IsNullOrWhiteSpace(benchmarkJson))
        {
            benchmarkIngestErrorKey = "Documents.QualityOperations.Benchmark.InvalidJson";
            return;
        }

        try
        {
            var run = JsonSerializer.Deserialize<IngestDocumentBenchmarkRunDto>(benchmarkJson, SavedViewJsonOptions);
            if (run is null)
            {
                benchmarkIngestErrorKey = "Documents.QualityOperations.Benchmark.InvalidJson";
                return;
            }

            var created = await CreateBenchmarkRunAsync(run);
            if (created is not null)
                benchmarkJson = string.Empty;
        }
        catch (JsonException)
        {
            benchmarkIngestErrorKey = "Documents.QualityOperations.Benchmark.InvalidJson";
        }
    }

    /// <summary>Benchmark execution mode.</summary>
    public enum DocumentBenchmarkMode
    {
        Offline = 0,
        Live = 1
    }

    /// <summary>Persisted benchmark run status.</summary>
    public enum DocumentBenchmarkRunStatus
    {
        Pending = 0,
        Completed = 1,
        Failed = 2
    }

    /// <summary>Benchmark measurement state.</summary>
    public enum DocumentBenchmarkMeasurementState
    {
        Measured = 0,
        ObservedZero = 1,
        NotMeasured = 2,
        Unavailable = 3,
        InsufficientSample = 4
    }

    /// <summary>Live-provider verification state.</summary>
    public enum DocumentBenchmarkLiveVerificationState
    {
        NotRequired = 0,
        Pending = 1,
        Verified = 2,
        Unavailable = 3
    }

    /// <summary>Externally produced benchmark run package.</summary>
    public sealed class IngestDocumentBenchmarkRunDto
    {
        public DocumentBenchmarkMode Mode { get; set; }
        public DocumentBenchmarkRunStatus Status { get; set; }
        public DateTimeOffset EvaluatedAt { get; set; }
        public string DatasetVersion { get; set; } = string.Empty;
        public string DatasetManifestHash { get; set; } = string.Empty;
        public string PipelineVersion { get; set; } = string.Empty;
        public string? ModelVersion { get; set; }
        public string ConfigurationVersion { get; set; } = string.Empty;
        public string ProtocolVersion { get; set; } = string.Empty;
        public string CohortKey { get; set; } = string.Empty;
        public string SupplierTemplateSplitVersion { get; set; } = string.Empty;
        public int SampleSize { get; set; }
        public int ExcludedCount { get; set; }
        public bool GroundTruthAvailable { get; set; }
        public DocumentBenchmarkLiveVerificationState LiveVerificationState { get; set; }
        public IReadOnlyList<string>? LimitationCodes { get; set; }
        public IReadOnlyList<string>? ExclusionReasonCodes { get; set; }
        public IReadOnlyList<IngestDocumentBenchmarkMetricDto>? RunMetrics { get; set; }
        public IReadOnlyList<IngestDocumentBenchmarkFamilyDto>? Families { get; set; }
        public ReadDocumentBenchmarkRunMeasurementsDto? Measurements { get; set; }
    }

    /// <summary>Externally produced benchmark metric package.</summary>
    public sealed class IngestDocumentBenchmarkMetricDto
    {
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public DocumentBenchmarkMeasurementState State { get; set; }
        public decimal? Value { get; set; }
        public int? Numerator { get; set; }
        public int? Denominator { get; set; }
        public int? SampleSize { get; set; }
        public string? Unit { get; set; }
        public decimal? ConfidenceLower { get; set; }
        public decimal? ConfidenceUpper { get; set; }
        public decimal? ConfidenceLevel { get; set; }
        public string? UncertaintyMethod { get; set; }
        public IReadOnlyList<string>? LimitationCodes { get; set; }
    }

    /// <summary>Externally produced benchmark family package.</summary>
    public sealed class IngestDocumentBenchmarkFamilyDto
    {
        public Guid? FamilyId { get; set; }
        public string FamilyName { get; set; } = string.Empty;
        public int SampleSize { get; set; }
        public IReadOnlyList<IngestDocumentBenchmarkMetricDto>? Metrics { get; set; }
        public IReadOnlyList<string>? SupplierLimitations { get; set; }
        public IReadOnlyList<string>? TemplateLimitations { get; set; }
        public IReadOnlyList<IngestDocumentBenchmarkDocumentResultDto>? DocumentResults { get; set; }
    }

    /// <summary>Externally produced permission-safe benchmark document result.</summary>
    public sealed class IngestDocumentBenchmarkDocumentResultDto
    {
        public string ReferenceId { get; set; } = string.Empty;
        public string MetricCode { get; set; } = string.Empty;
        public string MetricOutcome { get; set; } = string.Empty;
        public Guid? DocumentId { get; set; }
        public Guid? GroundTruthFamilyId { get; set; }
        public Guid? PredictedFamilyId { get; set; }
        public IReadOnlyList<string>? LimitationCodes { get; set; }
    }


    private DashboardMode selectedDashboardMode = DashboardMode.Live;
    private DocumentBenchmarkMode benchmarkMode = DocumentBenchmarkMode.Offline;
    private bool filtersExpanded = true;
    private string? datasetVersion;
    private string? pipelineVersion;
    private string? modelVersion;
    private string? configurationVersion;
    private string? cohortKey;
    private DateTime? fromUtc;
    private DateTime? toUtc;
    private string? provider;

    private ReadDocumentAutomationMetricsDto? automationMetrics;
    private ReadDocumentReleaseReadinessDto? releaseReadiness;
    private ReadDocumentBenchmarkRunPageDto? benchmarkRuns;
    private ReadDocumentBenchmarkRunDto? benchmarkRunDetail;

    private bool CanAccessQualityOperations => canAccessQualityOperations;
    private bool IsBusy => loadingDashboard || loadingSettings;
    private bool IsBenchmarkMode => selectedDashboardMode == DashboardMode.Offline;
    private bool IsLiveOperationsMode => selectedDashboardMode == DashboardMode.Live;
    private int SelectedModeTabIndex => IsLiveOperationsMode ? 0 : 1;

    [Inject]
    private ICqrsDataProvider CqrsDataProvider { get; set; } = default!;

    [Inject]
    private IConfiguration Configuration { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        selectedDashboardMode = ResolveConfiguredDefaultMode();
    }

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        canAccessQualityOperations = CurrentUser.IsAuthenticated && await CurrentUser.IsInRole("admin");
        await base.OnInitializedAsync();

        if (!CanAccessQualityOperations)
            return;

        await LoadSavedViewAsync();
        await ReloadDashboardAsync();
    }

    private async Task ReloadDashboardAsync()
    {
        if (!CanAccessQualityOperations)
            return;

        loadingDashboard = true;
        dashboardErrorKey = null;
        try
        {
            await LoadAutomationMetricsAsync();
            await LoadReleaseReadinessAsync();
            await LoadBenchmarkRunsAsync();
        }
        catch
        {
            dashboardErrorKey = "Documents.Pipeline.LoadError";
        }
        finally
        {
            loadingDashboard = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task SetDashboardTabAsync(int tabIndex)
    {
        var mode = tabIndex == 0 ? DashboardMode.Live : DashboardMode.Offline;
        if (selectedDashboardMode == mode)
            return;

        selectedDashboardMode = mode;
        await SaveOperationalViewAsync();
    }

    private Task SetBenchmarkModeAsync(DocumentBenchmarkMode mode)
    {
        benchmarkMode = mode;
        return Task.CompletedTask;
    }

    private async Task ApplyFiltersAsync()
    {
        await SaveOperationalViewAsync();
        await ReloadDashboardAsync();
        filtersExpanded = false;
    }

    private void SetFiltersExpanded(bool expanded)
    {
        filtersExpanded = expanded;
    }

    private async Task LoadAutomationMetricsAsync()
    {
        var query = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["fromUtc"] = fromUtc?.ToUniversalTime().ToString("O"),
            ["toUtc"] = toUtc?.ToUniversalTime().ToString("O")
        };

        automationMetrics = await CqrsDataProvider.SendAsync<ReadDocumentAutomationMetricsDto>(
            "api/Documents/extraction/metrics",
            HttpMethod.Get,
            null,
            query,
            CancellationToken.None);
    }

    private async Task LoadReleaseReadinessAsync()
    {
        releaseReadiness = await CqrsDataProvider.SendAsync<ReadDocumentReleaseReadinessDto>(
            "api/DocumentRelease/readiness",
            HttpMethod.Get,
            cancellationToken: CancellationToken.None);
    }

    private async Task LoadBenchmarkRunsAsync()
    {
        var query = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["mode"] = ((int)benchmarkMode).ToString(),
            ["datasetVersion"] = datasetVersion,
            ["pipelineVersion"] = pipelineVersion,
            ["modelVersion"] = modelVersion,
            ["configurationVersion"] = configurationVersion,
            ["fromUtc"] = fromUtc?.ToUniversalTime().ToString("O"),
            ["toUtc"] = toUtc?.ToUniversalTime().ToString("O")
        };

        benchmarkRuns = await CqrsDataProvider.SendAsync<ReadDocumentBenchmarkRunPageDto>(
            "api/DocumentBenchmark/runs",
            HttpMethod.Get,
            null,
            query,
            CancellationToken.None);

        var runId = benchmarkRuns?.Items.FirstOrDefault()?.RunId;
        if (runId is null || runId == Guid.Empty)
        {
            benchmarkRunDetail = null;
            return;
        }

        benchmarkRunDetail = await CqrsDataProvider.SendAsync<ReadDocumentBenchmarkRunDto>(
            $"api/DocumentBenchmark/runs/{runId.Value}",
            HttpMethod.Get,
            null,
            null,
            CancellationToken.None);
    }


    private async Task LoadSavedViewAsync()
    {
        loadingSettings = true;
        restoringSavedView = true;
        try
        {
            var setting = await CqrsDataProvider.SendAsync<DocumentReviewUserSetting>(
                "/api/UserSettingCqrs/GetByAppUserIdAndSettingName",
                HttpMethod.Get,
                null,
                new Dictionary<string, string?> { ["SettingName"] = SavedViewSettingName },
                CancellationToken.None);

            if (setting is null || string.IsNullOrWhiteSpace(setting.SettingValue))
                return;

            savedViewSettingId = setting.Id;
            var saved = JsonSerializer.Deserialize<QualityOperationsSavedView>(setting.SettingValue, SavedViewJsonOptions);
            if (saved is null)
                return;

            selectedDashboardMode = saved.Mode;
            benchmarkMode = saved.BenchmarkMode;
            datasetVersion = saved.DatasetVersion;
            pipelineVersion = saved.PipelineVersion;
            modelVersion = saved.ModelVersion;
            configurationVersion = saved.ConfigurationVersion;
            cohortKey = saved.CohortKey;
            fromUtc = saved.FromUtc;
            toUtc = saved.ToUtc;
            provider = saved.Provider;
        }
        catch
        {
            dashboardErrorKey = "Documents.Review.SettingsUnavailable";
        }
        finally
        {
            restoringSavedView = false;
            loadingSettings = false;
        }
    }

    private async Task SaveOperationalViewAsync()
    {
        if (!CanAccessQualityOperations || restoringSavedView)
            return;

        var payload = new QualityOperationsSavedView
        {
            Mode = selectedDashboardMode,
            BenchmarkMode = benchmarkMode,
            DatasetVersion = datasetVersion,
            PipelineVersion = pipelineVersion,
            ModelVersion = modelVersion,
            ConfigurationVersion = configurationVersion,
            CohortKey = cohortKey,
            FromUtc = fromUtc,
            ToUtc = toUtc,
            Provider = provider
        };

        var setting = new DocumentReviewUserSetting
        {
            Id = savedViewSettingId,
            AppUserId = CurrentUser.GetAppUserIdOrEmpty(),
            SettingName = SavedViewSettingName,
            SettingValue = JsonSerializer.Serialize(payload, SavedViewJsonOptions)
        };

        try
        {
            if (savedViewSettingId == Guid.Empty)
            {
                var created = await CqrsDataProvider.SendAsync<DocumentReviewUserSetting>(
                    "/api/UserSetting",
                    HttpMethod.Post,
                    setting,
                    null,
                    CancellationToken.None);

                savedViewSettingId = created?.Id ?? Guid.Empty;
            }
            else
            {
                await CqrsDataProvider.SendAsync<object>(
                    $"/api/UserSetting/{savedViewSettingId}",
                    HttpMethod.Put,
                    setting,
                    null,
                    CancellationToken.None);
            }
        }
        catch
        {
            dashboardErrorKey = "Documents.Review.SettingsUnavailable";
        }
    }

    private static string MetricBadgeColor(string? state) => state switch
    {
        "Measured" => "Color.Success",
        "ObservedZero" => "Color.Info",
        "InsufficientSample" => "Color.Warning",
        "NotMeasured" or "Unavailable" => "Color.Default",
        _ => "Color.Default"
    };

    private static bool IsMetricMissing(ReadDocumentBenchmarkMetricDto? metric) => metric is null
        || metric.State is 2 or 3 or 4
        || metric.Denominator is null;

    private DashboardMode ResolveConfiguredDefaultMode()
    {
        var configured = Configuration["Documents:QualityOperations:DefaultMode"]
            ?? Configuration["DocumentQualityOperations:DefaultMode"]
            ?? "Live";

        return Enum.TryParse<DashboardMode>(configured, true, out var parsed) ? parsed : DashboardMode.Live;
    }

    public enum DashboardMode
    {
        Offline,
        Live
    }

    public sealed class QualityOperationsSavedView
    {
        public DashboardMode Mode { get; set; } = DashboardMode.Live;
        public DocumentBenchmarkMode BenchmarkMode { get; set; } = DocumentBenchmarkMode.Offline;
        public string? DatasetVersion { get; set; }
        public string? PipelineVersion { get; set; }
        public string? ModelVersion { get; set; }
        public string? ConfigurationVersion { get; set; }
        public string? CohortKey { get; set; }
        public DateTime? FromUtc { get; set; }
        public DateTime? ToUtc { get; set; }
        public string? Provider { get; set; }
    }

    /// <summary>Metrics for document automation operations.</summary>
    public sealed class ReadDocumentAutomationMetricsDto
    {
        [JsonConverter(typeof(DocumentAutomationMetricsPeriodJsonConverter))]
        public DocumentAutomationMetricsPeriod Period { get; set; }
        public DateTime? FromUtc { get; set; }
        public DateTime? ToUtc { get; set; }
        public ReadDocumentAutomationEffectivePolicyDto EffectivePolicy { get; set; } = new();
        public ReadDocumentAutomationMetricsVolumeDto Volume { get; set; } = new();
        public ReadDocumentAutomationMetricsOutcomesDto Outcomes { get; set; } = new();
        public ReadDocumentAutomationExceptionsDto Exceptions { get; set; } = new();
        public IReadOnlyList<ReadDocumentAutomationBlockReasonDto> BlockReasons { get; set; } = [];
        public ReadDocumentAutomationCategoryReadinessDto CategoryReadiness { get; set; } = new();
    }

    /// <summary>Aggregation period for document automation metrics.</summary>
    public enum DocumentAutomationMetricsPeriod
    {
        Last7Days = 0,
        Last30Days = 1,
        Last90Days = 2,
        Custom = 3
    }

    /// <summary>Supports string and numeric automation metrics period values.</summary>
    public sealed class DocumentAutomationMetricsPeriodJsonConverter : JsonConverter<DocumentAutomationMetricsPeriod>
    {
        public override DocumentAutomationMetricsPeriod Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String)
            {
                var value = reader.GetString();
                if (Enum.TryParse(value, ignoreCase: true, out DocumentAutomationMetricsPeriod period)
                    && Enum.IsDefined(period))
                    return period;

                throw new JsonException($"Unsupported DocumentAutomationMetricsPeriod value: '{value}'.");
            }

            if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var numericValue))
            {
                var period = (DocumentAutomationMetricsPeriod)numericValue;
                if (Enum.IsDefined(period))
                    return period;

                throw new JsonException($"Unsupported DocumentAutomationMetricsPeriod number: {numericValue}.");
            }

            throw new JsonException("DocumentAutomationMetricsPeriod must be an enum name or numeric enum value.");
        }

        public override void Write(Utf8JsonWriter writer, DocumentAutomationMetricsPeriod value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToString());
        }
    }

    /// <summary>Effective policy used for document automation decisions.</summary>
    public sealed class ReadDocumentAutomationEffectivePolicyDto
    {
        public string PolicyVersion { get; set; } = string.Empty;
        public decimal LowConfidenceThreshold { get; set; }
        public bool RequireLowConfidenceConfirmation { get; set; }
        public int MinimumHumanReviewsForLearning { get; set; }
        public decimal MinimumUnchangedApprovalRateForLearning { get; set; }
    }

    /// <summary>Backend-compatible document automation volume contract.</summary>
    public sealed class ReadDocumentAutomationVolumeDto
    {
        public int TotalExtractions { get; set; }
        public int EligibleForAutomationDenominator { get; set; }
        public int HumanReviewedDenominator { get; set; }
        public int HistoricalApprovalsDenominator { get; set; }
    }

    /// <summary>Frontend document automation volume contract.</summary>
    public sealed class ReadDocumentAutomationMetricsVolumeDto
    {
        public int TotalExtractions { get; set; }
        public int EligibleForAutomationDenominator { get; set; }
        public int HumanReviewedDenominator { get; set; }
        public int HistoricalApprovalsDenominator { get; set; }
    }

    /// <summary>Backend-compatible document automation outcome contract.</summary>
    public sealed class ReadDocumentAutomationOutcomesDto
    {
        public int AutoApprovedDocuments { get; set; }
        public decimal AutoApprovalRate { get; set; }
        public int HumanVerifiedAutoApprovals { get; set; }
        public int CorrectedAfterAutoApproval { get; set; }
        public int UnknownProvenanceApprovals { get; set; }
    }

    /// <summary>Frontend document automation outcome contract.</summary>
    public sealed class ReadDocumentAutomationMetricsOutcomesDto
    {
        public int AutoApprovedDocuments { get; set; }
        public decimal AutoApprovalRate { get; set; }
        public int HumanVerifiedAutoApprovals { get; set; }
        public int CorrectedAfterAutoApproval { get; set; }
        public int UnknownProvenanceApprovals { get; set; }
    }

    /// <summary>Document automation exception counts.</summary>
    public sealed class ReadDocumentAutomationExceptionsDto
    {
        public int UnclassifiedDocuments { get; set; }
        public int FailedDocuments { get; set; }
        public int AnalysisIncompleteDocuments { get; set; }
        public int AnalysisIncompatibleDocuments { get; set; }
        public int UnknownConfidenceDocuments { get; set; }
        public int PendingReviewDocuments { get; set; }
    }

    /// <summary>Calculates a bounded percentage for a numerator and denominator pair.</summary>
    private static double GetPercentage(int numerator, int denominator)
    {
        if (denominator <= 0)
            return 0;

        return Math.Clamp(numerator * 100d / denominator, 0d, 100d);
    }

    /// <summary>Calculates a bounded percentage for a decimal numerator and denominator pair.</summary>
    private static double GetPercentage(decimal numerator, decimal denominator)
    {
        if (denominator <= 0)
            return 0;

        return (double)Math.Clamp(numerator * 100m / denominator, 0m, 100m);
    }

    /// <summary>Formats decimal metric values consistently.</summary>
    private static string FormatDecimal(decimal value) =>
        value.ToString("0.########", CultureInfo.InvariantCulture);

    /// <summary>Formats a UTC boundary in the local time zone.</summary>
    private static string FormatUtcDate(DateTime? value) =>
        value.HasValue ? value.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : "-";

    /// <summary>Ranks block reasons from highest to lowest document count.</summary>
    private static IReadOnlyList<ReadDocumentAutomationBlockReasonDto> GetRankedBlockReasons(
        IReadOnlyList<ReadDocumentAutomationBlockReasonDto>? blockReasons)
    {
        if (blockReasons is null || blockReasons.Count == 0)
            return [];

        return blockReasons
            .OrderByDescending(reason => reason.DocumentCount)
            .ThenBy(reason => reason.ReasonCode, StringComparer.Ordinal)
            .ToArray();
    }


    public sealed class ReadDocumentAutomationBlockReasonDto
    {
        public string ReasonCode { get; set; } = string.Empty;
        public int DocumentCount { get; set; }
    }

    public sealed class ReadDocumentAutomationCategoryReadinessDto
    {
        public int OffCategories { get; set; }
        public int LearningCategoriesReady { get; set; }
        public int LearningCategoriesNotReady { get; set; }
        public int OnCategories { get; set; }
    }

    public sealed class ReadDocumentReleaseReadinessDto
    {
        public int? Decision { get; set; }
        public string PipelineVersion { get; set; } = string.Empty;
        public string BenchmarkProtocolVersion { get; set; } = string.Empty;
        public DateTimeOffset? EvaluatedAt { get; set; }
        public IReadOnlyList<ReadDocumentReleaseGateDto> Gates { get; set; } = [];
        public IReadOnlyList<ReadDocumentReleaseSignOffDto> SignOffs { get; set; } = [];
        public IReadOnlyList<string> ReasonCodes { get; set; } = [];
    }

    public sealed class ReadDocumentReleaseGateDto
    {
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int? Status { get; set; }
        public string? Evidence { get; set; }
        public IReadOnlyList<string> ReasonCodes { get; set; } = [];
    }

    public sealed class ReadDocumentReleaseSignOffDto
    {
        public string Role { get; set; } = string.Empty;
        public bool Approved { get; set; }
        public string? Evidence { get; set; }
        public DateOnly? ApprovedAt { get; set; }
    }

    public sealed class ReadDocumentBenchmarkRunPageDto
    {
        public IReadOnlyList<ReadDocumentBenchmarkRunSummaryDto> Items { get; set; } = [];
        public string? ContinuationToken { get; set; }
        public int TotalMatchingCount { get; set; }
    }

    public sealed class ReadDocumentBenchmarkRunSummaryDto
    {
        public Guid RunId { get; set; }
        public int? Mode { get; set; }
        public int? Status { get; set; }
        public DateTimeOffset? EvaluatedAt { get; set; }
        public string? OperatorId { get; set; }
        public string DatasetVersion { get; set; } = string.Empty;
        public string DatasetManifestHash { get; set; } = string.Empty;
        public string PipelineVersion { get; set; } = string.Empty;
        public string? ModelVersion { get; set; }
        public string ConfigurationVersion { get; set; } = string.Empty;
        public string ProtocolVersion { get; set; } = string.Empty;
        public string CohortKey { get; set; } = string.Empty;
        public int SampleSize { get; set; }
        public string SupplierTemplateSplitVersion { get; set; } = string.Empty;
        public int? LiveVerificationState { get; set; }
        public bool GroundTruthAvailable { get; set; }
        public IReadOnlyList<string> LimitationCodes { get; set; } = [];
    }

    public sealed class ReadDocumentBenchmarkRunDto
    {
        public ReadDocumentBenchmarkRunSummaryDto Summary { get; set; } = new();
        public IReadOnlyList<ReadDocumentBenchmarkFamilyDto> Families { get; set; } = [];
        public IReadOnlyList<ReadDocumentBenchmarkMetricDto> RunMetrics { get; set; } = [];
        public ReadDocumentBenchmarkRunMeasurementsDto Measurements { get; set; } = new();
        public IReadOnlyList<string> ExclusionReasonCodes { get; set; } = [];
    }

    public sealed class ReadDocumentBenchmarkMetricDto
    {
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int? State { get; set; }
        public decimal? Value { get; set; }
        public int? Numerator { get; set; }
        public int? Denominator { get; set; }
        public int? SampleSize { get; set; }
        public string? Unit { get; set; }
        public string CohortKey { get; set; } = string.Empty;
        public ReadDocumentBenchmarkConfidenceIntervalDto? ConfidenceInterval { get; set; }
        public IReadOnlyList<string> LimitationCodes { get; set; } = [];
    }

    public sealed class ReadDocumentBenchmarkConfidenceIntervalDto
    {
        public decimal Lower { get; set; }
        public decimal Upper { get; set; }
        public decimal Level { get; set; }
        public string Method { get; set; } = string.Empty;
    }

    public sealed class ReadDocumentBenchmarkFamilyDto
    {
        public Guid? DocumentFamilyId { get; set; }
        public string DocumentFamilyName { get; set; } = string.Empty;
        public int? State { get; set; }
        public int SampleSize { get; set; }
        public IReadOnlyList<ReadDocumentBenchmarkMetricDto> Metrics { get; set; } = [];
        public IReadOnlyList<string> SupplierLimitations { get; set; } = [];
        public IReadOnlyList<string> TemplateLimitations { get; set; } = [];
    }

    public sealed class ReadDocumentBenchmarkRunMeasurementsDto
    {
        public int? EndToEndP50Milliseconds { get; set; }
        public int? EndToEndP95Milliseconds { get; set; }
        public int? EndToEndP99Milliseconds { get; set; }
        public int? LatencySampleSize { get; set; }
        public decimal? CostPerDocument { get; set; }
        public decimal? CostPerPage { get; set; }
        public string? CostCurrency { get; set; }
        public int? CostDocumentBasis { get; set; }
        public int? CostPageBasis { get; set; }
        public bool CostProviderVerified { get; set; }
    }

}

