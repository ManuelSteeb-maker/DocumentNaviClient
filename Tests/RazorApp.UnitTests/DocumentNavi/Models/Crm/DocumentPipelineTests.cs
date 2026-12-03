using Razor.Components.Indicators;
using System.Text.Json;
using DocumentNavi.Models.Crm;
using DocumentNavi.Models.Crm.DocumentExtraction;

namespace RazorApp.UnitTests.DocumentNavi.Models.Crm;

/// <summary>Regression coverage for backend-driven scan stage and key-field mapping.</summary>
public sealed class DocumentPipelineTests
{
    /// <summary>Quick-view cards recognize backend per-field key flags and embedded label definitions.</summary>
    [Fact]
    public void KeyFields_UseEmbeddedDefinitionsAndFieldFlags()
    {
        var extraction = new ReadDocumentExtractionDto
        {
            Fields =
            [
                new() { FieldKey = "Ignored", Value = "not a key" },
                new() { FieldKey = "Total", Value = "42", IsKeyField = true, LabelKey = "Invoice.Total", SortOrder = 2 },
                new() { FieldKey = "Vendor", Value = "Supplier", Definition = new() { IsKeyField = true, LabelKey = "Invoice.Vendor", SortOrder = 1 } }
            ]
        };
        Assert.Equal(new[] { "Invoice.Vendor", "Invoice.Total" }, DocumentPipeline.KeyFields(extraction).Select(f => f.LabelKey));
    }

    /// <summary>Absent persisted stages must never pretend the scan succeeded.</summary>
    [Fact]
    public void MissingSteps_RemainPending()
    {
        var steps = DocumentPipeline.BuildSteps([], new() { ApprovalStatus = DocumentApprovalStatus.Approved }, key => key);
        Assert.Equal(5, steps.Count);
        Assert.Equal(PipelineStepState.Succeeded, steps[0].State);
        Assert.All(steps.Skip(1), step => Assert.Equal(PipelineStepState.Pending, step.State));
    }

    /// <summary>A new partial attempt must not borrow earlier successful stages.</summary>
    [Fact]
    public void LatestAttempt_DoesNotMixOldSuccessWithRunningStage()
    {
        var records = Enum.GetValues<DocumentProcessingStep>().Select(s => new ReadDocumentProcessingStepDto
        { Step = s, State = DocumentProcessingStepState.Succeeded, Attempt = 1 }).ToList();
        records.Add(new() { Step = DocumentProcessingStep.Ocr, State = DocumentProcessingStepState.Running, Attempt = 2 });
        var steps = DocumentPipeline.BuildSteps(records, new() { ApprovalStatus = DocumentApprovalStatus.Approved }, key => key);
        Assert.Equal(PipelineStepState.Running, steps[1].State);
        Assert.All(steps.Skip(2), s => Assert.Equal(PipelineStepState.Pending, s.State));
    }

    /// <summary>Durations use completed timestamps and failed stages show only generic localized feedback.</summary>
    [Theory]
    [InlineData(DocumentProcessingStepState.Failed, PipelineStepState.Failed)]
    [InlineData(DocumentProcessingStepState.Warning, PipelineStepState.Warning)]
    [InlineData(DocumentProcessingStepState.Skipped, PipelineStepState.Skipped)]
    public void StageStateAndDuration_AreMappedSafely(DocumentProcessingStepState state, PipelineStepState expected)
    {
        var start = DateTimeOffset.UtcNow;
        var steps = DocumentPipeline.BuildSteps([new()
        {
            Step = DocumentProcessingStep.Classification, State = state, StartedAt = start,
            FinishedAt = start.AddSeconds(3), ErrorCode = "secret", ErrorMessage = "raw service exception"
        }], null, key => $"localized:{key}");
        Assert.Equal(expected, steps[2].State);
        Assert.Equal(TimeSpan.FromSeconds(3), steps[2].Duration);
        Assert.Equal(state == DocumentProcessingStepState.Failed ? "localized:Documents.Pipeline.StepFailed" : null, steps[2].ErrorText);
    }

    /// <summary>Review uses explicit decisions and the framework's default 0.7 confidence boundary.</summary>
    [Theory]
    [InlineData(DocumentApprovalStatus.Approved, 0.2, PipelineStepState.Succeeded)]
    [InlineData(DocumentApprovalStatus.Rejected, 0.9, PipelineStepState.Failed)]
    [InlineData(DocumentApprovalStatus.Pending, 0.69, PipelineStepState.Warning)]
    [InlineData(DocumentApprovalStatus.Pending, 0.7, PipelineStepState.Pending)]
    public void ReviewDecisionAndConfidence_MapCorrectly(DocumentApprovalStatus approval, double confidence, PipelineStepState expected)
    {
        Assert.Equal(0.7m, DocumentPipeline.ReviewThresholds.MediumThreshold);
        var steps = DocumentPipeline.BuildSteps([new() { Step = DocumentProcessingStep.Analysis, State = DocumentProcessingStepState.Succeeded }],
            new() { ApprovalStatus = approval, ClassificationConfidence = 0.95m, Fields = [new() { Confidence = (decimal)confidence }] }, key => key);
        Assert.Equal(expected, steps[^1].State);
        if (approval != DocumentApprovalStatus.Pending)
            Assert.Equal($"Documents.Review.{approval}", steps[^1].Subtitle);
    }

    /// <summary>Definitions select only four key fields in stable backend sort order.</summary>
    [Fact]
    public void KeyFields_UseDefinitionsAndExistingFields()
    {
        var category = Guid.NewGuid();
        var extraction = new ReadDocumentExtractionDto
        {
            CategoryId = category,
            Fields = Enumerable.Range(0, 6).Select(i => new ReadDocumentExtractedFieldDto { FieldKey = $"f{i}", Value = $"v{i}" }).ToList(),
            FieldDefinitions = Enumerable.Range(0, 6).Select(i => new ReadDocumentFieldDefinitionDto
            { FieldKey = $"f{i}", LabelKey = $"label{i}", CategoryId = category, IsKeyField = i > 0, SortOrder = 6 - i }).ToList()
        };
        var cards = DocumentPipeline.KeyFields(extraction);
        Assert.Equal(4, cards.Count);
        Assert.Equal(new[] { "label5", "label4", "label3", "label2" }, cards.Select(c => c.LabelKey));
    }

    /// <summary>Summary values are used only when recognizable as existing field records, never by guessing other shapes.</summary>
    [Fact]
    public void KeyFields_PreferRecognizedSummaryAndRejectCrossScopeDefinitions()
    {
        var category = Guid.NewGuid();
        var extraction = new ReadDocumentExtractionDto
        {
            CategoryId = category,
            KeyValues = [new() { FieldKey = "Amount", Value = "summary" }],
            Fields = [new() { FieldKey = "Amount", Value = "original" }],
            FieldDefinitions =
            [
                new() { CategoryId = Guid.NewGuid(), FieldKey = "Amount", LabelKey = "wrong", IsKeyField = true },
                new() { CategoryId = category, FieldKey = "Amount", LabelKey = "correct", IsKeyField = true }
            ]
        };
        var card = Assert.Single(DocumentPipeline.KeyFields(extraction));
        Assert.Equal("correct", card.LabelKey);
        Assert.Equal("summary", card.Field.Value);
        extraction.KeyValues = [];
        Assert.Equal("original", Assert.Single(DocumentPipeline.KeyFields(extraction)).Field.Value);
    }

    /// <summary>Pending review subtitles report the exact number of fields below the review confidence boundary.</summary>
    [Fact]
    public void LowConfidenceSubtitle_ShowsFieldCount()
    {
        var steps = DocumentPipeline.BuildSteps([new() { Step = DocumentProcessingStep.Analysis, State = DocumentProcessingStepState.Succeeded }],
            new() { Fields = [new() { Confidence = 0.5m }, new() { Confidence = 0.69m }, new() { Confidence = 0.7m }] }, key => key);
        Assert.Equal("2 Documents.Pipeline.FieldsBelowThreshold 70%", steps[^1].Subtitle);
    }

    /// <summary>Integer stage enums deserialize as defined by the supplied backend contracts.</summary>
    [Fact]
    public void ProcessingContract_DeserializesIntegerEnums()
    {
        var record = JsonSerializer.Deserialize<ReadDocumentProcessingStepDto>(
            """{"step":0,"state":0,"attempt":2}""", new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Equal(DocumentProcessingStep.Ocr, record.Step);
        Assert.Equal(DocumentProcessingStepState.Running, record.State);
        Assert.Equal(2, record.Attempt);
    }
}
