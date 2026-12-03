using Razor.Components.Indicators;
using DocumentNavi.Models.Crm.DocumentExtraction;
using DocumentNavi.Models.Crm.DocumentReview;

namespace DocumentNavi.Models.Crm;

/// <summary>Pure mapping of persisted scan data to the framework indicators.</summary>
public static class DocumentPipeline
{
    /// <summary>Shared framework indicator thresholds with the document review boundary at 0.7.</summary>
    public static ConfidenceThresholds ReviewThresholds => new() { MediumThreshold = 0.7m };
    /// <summary>Builds five stages without mixing different scan attempts or exposing raw error messages.</summary>
    public static IReadOnlyList<PipelineStep> BuildSteps(
        IEnumerable<ReadDocumentProcessingStepDto> records, ReadDocumentExtractionDto? extraction,
        Func<string, string> translate, bool scanStarting = false)
    {
        var all = records.ToArray();
        var latest = all.Length == 0 ? [] : all.Where(s => s.Attempt == all.Max(x => x.Attempt)).ToArray();
        var result = new List<PipelineStep>
        {
            new() { Key = "Upload", TitleKey = "Documents.Pipeline.Upload", State = PipelineStepState.Succeeded }
        };
        foreach (var stage in Enum.GetValues<DocumentProcessingStep>())
        {
            var record = latest.Where(s => s.Step == stage).OrderByDescending(s => s.StartedAt).FirstOrDefault();
            result.Add(new PipelineStep
            {
                Key = stage.ToString(),
                TitleKey = $"Documents.Pipeline.{stage}",
                State = scanStarting || record is null ? PipelineStepState.Pending : record.State switch
                {
                    DocumentProcessingStepState.Running => PipelineStepState.Running,
                    DocumentProcessingStepState.Succeeded => PipelineStepState.Succeeded,
                    DocumentProcessingStepState.Warning => PipelineStepState.Warning,
                    DocumentProcessingStepState.Failed => PipelineStepState.Failed,
                    DocumentProcessingStepState.Skipped => PipelineStepState.Skipped,
                    _ => PipelineStepState.Pending
                },
                Duration = !scanStarting && record?.StartedAt is { } start && record.FinishedAt is { } finish && finish >= start
                    ? finish - start : null,
                ErrorText = !scanStarting && record?.State == DocumentProcessingStepState.Failed
                    ? translate("Documents.Pipeline.StepFailed") : null
            });
        }
        var analysis = latest.Where(s => s.Step == DocumentProcessingStep.Analysis)
            .OrderByDescending(s => s.StartedAt).FirstOrDefault();
        var analyzed = result[^1].State is PipelineStepState.Succeeded or PipelineStepState.Warning
            && (extraction?.ExtractedAt == default || analysis?.StartedAt is not { } analysisStart
                || extraction is not null && DateTime.SpecifyKind(extraction.ExtractedAt, DateTimeKind.Utc) >= analysisStart.UtcDateTime);
        result.Add(new PipelineStep
        {
            Key = "Review",
            TitleKey = "Documents.Pipeline.Review",
            Subtitle = !analyzed || extraction is null ? null : extraction.ApprovalStatus switch
            {
                DocumentApprovalStatus.Approved => translate("Documents.Review.Approved"),
                DocumentApprovalStatus.Rejected => translate("Documents.Review.Rejected"),
                _ => $"{extraction.Fields.Count(f => f.Confidence < ReviewThresholds.MediumThreshold)} " +
                     $"{translate("Documents.Pipeline.FieldsBelowThreshold")} {ReviewThresholds.MediumThreshold * 100:0}%"
            },
            State = !analyzed || extraction is null ? PipelineStepState.Pending : extraction.ApprovalStatus switch
            {
                DocumentApprovalStatus.Approved => PipelineStepState.Succeeded,
                DocumentApprovalStatus.Rejected => PipelineStepState.Failed,
                _ => NeedsReview(extraction) ? PipelineStepState.Warning : PipelineStepState.Pending
            }
        });
        return result;
    }

    /// <summary>Uses the document indicator's medium confidence boundary for pending review warnings.</summary>
    public static bool NeedsReview(ReadDocumentExtractionDto extraction) =>
        extraction.ClassificationConfidence < ReviewThresholds.MediumThreshold ||
        extraction.Fields.Any(f => f.Confidence < ReviewThresholds.MediumThreshold);

    /// <summary>Selects at most four summary fields, preferring backend key-field definitions.</summary>
    public static IReadOnlyList<(string LabelKey, ReadDocumentExtractedFieldDto Field)> KeyFields(ReadDocumentExtractionDto extraction)
    {
        var fields = SummaryFields(extraction);
        var embedded = fields.Where(f => f.IsKeyField || f.Definition?.IsKeyField == true)
            .OrderBy(f => f.Definition?.SortOrder ?? f.SortOrder).ThenBy(f => f.FieldKey, StringComparer.Ordinal)
            .Take(4).Select(f => (DocumentReviewMapping.Label(extraction, f), f)).ToArray();
        if (embedded.Length > 0) return embedded;
        var modelId = extraction.PrebuiltDocumentModelId ??
            (Guid.TryParse(extraction.ModelId, out var parsedModelId) ? parsedModelId : (Guid?)null);
        if (extraction.FieldDefinitions.Count > 0)
            return extraction.FieldDefinitions.Where(d => d.IsKeyField && (d.CategoryId.HasValue ^ d.PrebuiltDocumentModelId.HasValue)
                    && (d.CategoryId.HasValue && d.CategoryId == extraction.CategoryId ||
                        d.PrebuiltDocumentModelId.HasValue && d.PrebuiltDocumentModelId == modelId))
                .OrderBy(d => d.SortOrder).ThenBy(d => d.FieldKey, StringComparer.Ordinal)
                .Select(d => (d.LabelKey, Field: fields.FirstOrDefault(f => f.FieldKey.Equals(d.FieldKey, StringComparison.OrdinalIgnoreCase))))
                .Where(x => x.Field is not null).Take(4).Select(x => (x.LabelKey, x.Field!)).ToArray();
        return fields.OrderBy(f => f.FieldKey, StringComparer.Ordinal).Take(4)
            .Select(f => ($"Documents.Fields.{f.FieldKey}", f)).ToArray();
    }

    private static IReadOnlyList<ReadDocumentExtractedFieldDto> SummaryFields(ReadDocumentExtractionDto extraction)
    {
        var keyValues = extraction.KeyValues ?? [];
        if (keyValues.Count == 0) return extraction.Fields;
        return keyValues.Concat(extraction.Fields.Where(f => !keyValues.Any(s =>
            s.FieldKey.Equals(f.FieldKey, StringComparison.OrdinalIgnoreCase)))).ToArray();
    }
}
