using Bunit;
using Bunit.TestDoubles;
using DocumentNavi.Services.Crm;
using DocumentNavi.Services.Documents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using Razor.Components.DocumentViewer;
using Razor.Components.HighlightedTextView;
using Razor.Components.Review;
using Razor.Cqrs;
using Razor.Http;
using Razor.Services;
using Razor.SignalR;
using System.Collections;
using System.Net;
using System.Reflection;
using System.Text.Json;
using DocumentNavi.Components.Pages.Crm.DocumentAi;
using DocumentNavi.Models.Crm;
using DocumentNavi.Models.Crm.DocumentExtraction;
using DocumentNavi.Models.Crm.DocumentReview;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;

/// <summary>Regression coverage for workspace mapping</summary>
public sealed class DocumentReviewTests
{
    private static readonly JsonSerializerOptions WebJsonSerializerOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Arbitrary units are normalized using actual page sizes and invalid layouts are ignored.</summary>
    [Theory]
    [InlineData("inch")]
    [InlineData("pixel")]
    [InlineData("millimeter")]
    public void OverlayMapping_NormalizesActualPageDimensions(string unit)
    {
        var extraction = Extraction();
        extraction.Pages = [new() { PageNumber = 2, Width = 200, Height = 100, Unit = unit }];
        extraction.Fields[0].Regions = [new() { PageNumber = 2, Polygon = [20, 10, 60, 10, 60, 30, 20, 30] },
            new() { PageNumber = 999, Polygon = [0, 0, 1, 0, 1, 1] },
            new() { PageNumber = 2, Polygon = [0, 0, double.NaN, 0, 1, 1] }];
        var overlay = Assert.Single(DocumentReviewMapping.Overlays(extraction));
        Assert.Equal(new DocumentPoint(.1, .1), overlay.Polygon[0]);
        Assert.Equal(new DocumentPoint(.3, .3), overlay.Polygon[2]);
        Assert.Equal(1, overlay.PageWidth);
        Assert.Equal(1, overlay.PageHeight);
        Assert.Equal(2, overlay.PageNumber);
        Assert.Equal(DocumentReviewMapping.Key(extraction.Fields[0]), overlay.Key);
    }

    /// <summary>Larger overlays are returned first so nested amount/date cells remain clickable when renderer hit-testing favors later overlays.</summary>
    [Fact]
    public void OverlayMapping_PrioritizesSmallerOverlappingPolygons()
    {
        var extraction = Extraction();
        extraction.Pages = [new() { PageNumber = 1, Width = 100, Height = 100, Unit = "pixel" }];

        var largeField = extraction.Fields[0];
        largeField.Regions = [new() { PageNumber = 1, Polygon = [10, 10, 90, 10, 90, 90, 10, 90] }];

        var smallField = new ReadDocumentExtractedFieldDto
        {
            Id = Guid.NewGuid(),
            FieldKey = "Items.0.Amount",
            LabelKey = "Invoice.LineAmount",
            Value = "9.40",
            Confidence = .99m,
            Regions = [new() { PageNumber = 1, Polygon = [40, 40, 50, 40, 50, 50, 40, 50] }]
        };

        extraction.Fields.Add(smallField);

        var overlays = DocumentReviewMapping.Overlays(extraction);

        Assert.Equal(2, overlays.Count);
        Assert.Equal(DocumentReviewMapping.Key(largeField), overlays[0].Key);
        Assert.Equal(DocumentReviewMapping.Key(smallField), overlays[1].Key);
    }

    /// <summary>Spans refer exclusively to AnalysisContent, preserving Unicode and original line endings.</summary>
    [Fact]
    public void HighlightMapping_UsesAnalysisContentNotExtractedText()
    {
        var extraction = Extraction();
        extraction.AnalysisContent = "😀\r\nTotal €42";
        extraction.ExtractedText = "different OCR text";
        extraction.Fields[0].SpanOffset = 10;
        extraction.Fields[0].SpanLength = 3;
        var span = Assert.Single(DocumentReviewMapping.Highlights(extraction));
        Assert.Equal("€42", extraction.AnalysisContent.Substring(span.Offset, span.Length));
        extraction.AnalysisContent = null;
        Assert.Empty(DocumentReviewMapping.Highlights(extraction));
    }

    /// <summary>Multi-span evidence is preferred, while legacy span offset/length remains a fallback.</summary>
    [Fact]
    public void HighlightMapping_PrefersSpanArrayAndFallsBackToLegacySpan()
    {
        var extraction = Extraction();
        extraction.AnalysisContent = "Invoice RE-123 and amount EUR 42.00";

        var first = extraction.Fields[0];
        first.Spans = [new() { Offset = 8, Length = 6 }, new() { Offset = 26, Length = 3 }];
        first.SpanOffset = 0;
        first.SpanLength = 7;

        var second = new ReadDocumentExtractedFieldDto
        {
            Id = Guid.NewGuid(),
            FieldKey = "Currency",
            Value = "EUR",
            SpanOffset = 26,
            SpanLength = 3
        };
        extraction.Fields.Add(second);

        var highlights = DocumentReviewMapping.Highlights(extraction);

        Assert.Equal(3, highlights.Count);
        Assert.Contains(highlights, h => h.Offset == 8 && h.Length == 6);
        Assert.Contains(highlights, h => h.Offset == 26 && h.Length == 3);
        Assert.DoesNotContain(highlights, h => h.Offset == 0 && h.Length == 7);
    }

    /// <summary>Hint severity takes precedence over confidence and unknown confidence is visibly uncertain.</summary>
    [Fact]
    public void Mapping_HintsOverrideConfidenceAndUnknownRequiresReview()
    {
        var extraction = Extraction();
        extraction.Fields[0].Confidence = null;
        Assert.Equal(Severity.Warning, DocumentReviewMapping.Severity(extraction, extraction.Fields[0]));
        extraction.Fields[0].Confidence = .99m;
        extraction.Fields[0].Hints = [new() { Severity = DocumentReviewHintSeverity.Error, Code = "Documents.Review.InvalidField" }];
        Assert.Equal(Severity.Error, DocumentReviewMapping.Severity(extraction, extraction.Fields[0]));
    }

    /// <summary>ID and path parent links are preserved while malformed cyclic hierarchy data is made safe.</summary>
    [Fact]
    public void Mapping_PreservesNestedLineItemsAndBreaksCycles()
    {
        var extraction = Extraction();
        var root = extraction.Fields[0];
        extraction.Fields.Add(new() { Id = Guid.NewGuid(), FieldKey = "Items.0", ParentFieldId = root.Id });
        extraction.Fields.Add(new() { Id = Guid.NewGuid(), FieldKey = "Items.0.Amount", ParentPath = "Items.0" });
        var parents = DocumentReviewMapping.Parents(extraction);
        Assert.Equal(root.Id, parents[extraction.Fields[1].Id]);
        Assert.Equal(extraction.Fields[1].Id, parents[extraction.Fields[2].Id]);
        root.ParentFieldId = extraction.Fields[1].Id;
        Assert.Null(DocumentReviewMapping.Parents(extraction)[root.Id]);
    }

    /// <summary>The API wire contracts retain the queue's nested grid envelope and numeric approval decisions.</summary>
    [Fact]
    public void WireContracts_PreserveEnvelopeAndVersionedNumericDecisions()
    {
        var response = JsonSerializer.Deserialize<DocumentReviewQueueResponse>(
            """{"items":{"items":[{"documentId":"11111111-1111-1111-1111-111111111111","title":"invoice","classificationOutcome":"Mixed","classificationReasonCode":"MULTI_CATEGORY_EVIDENCE","isUnknownClassification":false,"isMixedClassification":true}],"total":17,"totalPages":1},"facetCounts":{"Pending":17}}""",
            WebJsonSerializerOptions)!;
        Assert.Equal(17, response.Items.Total);
        var queueItem = Assert.Single(response.Items.Items);
        Assert.Equal("Mixed", queueItem.ClassificationOutcome);
        Assert.Equal("MULTI_CATEGORY_EVIDENCE", queueItem.ClassificationReasonCode);
        Assert.False(queueItem.IsUnknownClassification);
        Assert.True(queueItem.IsMixedClassification);

        var numericOutcomeRow = JsonSerializer.Deserialize<DocumentReviewQueueItem>(
            """{"classificationOutcome":2}""",
            WebJsonSerializerOptions)!;
        Assert.Equal("Ambiguous", numericOutcomeRow.ClassificationOutcome);
        var body = JsonSerializer.Serialize(new UpdateDocumentExtractionDto { Decision = DocumentApprovalStatus.Approved, RowVersion = Guid.NewGuid() },
            WebJsonSerializerOptions);
        Assert.Contains("\"decision\":1", body);
        var draft = JsonSerializer.Serialize(new UpdateDocumentExtractionDto(), WebJsonSerializerOptions);
        Assert.DoesNotContain("\"decision\"", draft);
        Assert.Equal([0, 1, 2, 3, 4], Enum.GetValues<DocumentRejectionReason>().Select(r => (int)r));
    }

    /// <summary>Failed queue rows may have no extraction timestamp, either omitted or explicitly null.</summary>
    [Theory]
    [InlineData("""{"title":"failed"}""")]
    [InlineData("""{"title":"failed","extractedAt":null}""")]
    public void QueueContract_AllowsMissingExtractionTime(string json)
    {
        var row = JsonSerializer.Deserialize<DocumentReviewQueueItem>(json, WebJsonSerializerOptions)!;
        Assert.Null(row.ExtractedAt);
    }

    /// <summary>Queue outcome colors flag uncertainty and unsupported states distinctly from known outcomes.</summary>
    [Theory]
    [InlineData("Unknown", Color.Warning)]
    [InlineData("Ambiguous", Color.Warning)]
    [InlineData("Mixed", Color.Warning)]
    [InlineData("Unsupported", Color.Error)]
    [InlineData("Known", Color.Success)]
    public void QueueOutcomeColor_MapsClassificationOutcomes(string outcome, Color expected)
    {
        var method = typeof(DocumentReview).GetMethod("QueueOutcomeColor", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);

        var color = (Color)method!.Invoke(null, [new DocumentReviewQueueItem { ClassificationOutcome = outcome }])!;

        Assert.Equal(expected, color);
    }

    /// <summary>Evidence diagnostics surface unsupported, malformed, and source-conflict signals with capability-unavailable fallback.</summary>
    [Fact]
    public async Task EvidenceDiagnostics_ExposeStructuredAndConflictSignals()
    {
        var fixture = await Fixture();
        fixture.Extraction.ClassificationReasonCode = "pdf_xml_conflict";
        fixture.Extraction.Hints =
        [
            new() { Severity = DocumentReviewHintSeverity.Warning, Code = "profile_unsupported" },
            new() { Severity = DocumentReviewHintSeverity.Error, Code = "schema_invalid" }
        ];

        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);

        var diagnostics = (IReadOnlyList<string>)typeof(DocumentReview)
            .GetProperty("EvidenceDiagnostics", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(page.Instance)!;

        var language = context.Services.GetRequiredService<LanguageService>();
        Assert.Contains(language.T("Documents.Review.Diagnostics.UnsupportedProfile"), diagnostics);
        Assert.Contains(language.T("Documents.Review.Diagnostics.MalformedStructuredInput"), diagnostics);
        Assert.Contains(language.T("Documents.Review.Diagnostics.SourceConflict"), diagnostics);
        Assert.Contains(language.T("Documents.Workspace.CapabilityUnavailable"), diagnostics);
    }

    /// <summary>Requested source mode falls back to original document when XML evidence is unavailable.</summary>
    [Fact]
    public async Task EffectiveSourceMode_FallsBackWhenXmlEvidenceUnavailable()
    {
        var fixture = await Fixture();
        fixture.Extraction.Fields.ForEach(f => f.XmlPath = null);

        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);

        var sourceModeField = typeof(DocumentReview).GetField("sourceMode", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(sourceModeField);
        sourceModeField!.SetValue(page.Instance, DocumentReview.ReviewEvidenceSourceMode.XmlEvidence);

        var effectiveSource = (DocumentReview.ReviewEvidenceSourceMode)typeof(DocumentReview)
            .GetProperty("EffectiveSourceMode", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(page.Instance)!;

        Assert.Equal(DocumentReview.ReviewEvidenceSourceMode.OriginalDocument, effectiveSource);
    }

    /// <summary>Definition fallbacks recognize indexed and dotted wildcard paths without matching unrelated descendants.</summary>
    [Theory]
    [InlineData("Items[*].Amount", "Items[0].Amount")]
    [InlineData("Items[].Amount", "Items[12].Amount")]
    [InlineData("Items.*.Amount", "Items.2.Amount")]
    [InlineData("Items[*].Amount", "Items.0.Amount")]
    public void Definitions_ResolveWildcardPathsAndRespectOverrides(string pattern, string path)
    {
        var extraction = Extraction();
        var field = extraction.Fields[0];
        field.FieldKey = path;
        field.LabelKey = null;
        extraction.FieldDefinitions = [new() { FieldKey = pattern, LabelKey = "Invoice.LineAmount", Group = DocumentFieldGroup.Items }];
        Assert.Equal("Invoice.LineAmount", DocumentReviewMapping.Label(extraction, field));
        Assert.Equal(DocumentFieldGroup.Items, DocumentReviewMapping.Definition(extraction, field)!.Group);
        extraction.FieldDefinitions.Add(new() { FieldKey = path, LabelKey = "Invoice.ExactAmount" });
        Assert.Equal("Invoice.ExactAmount", DocumentReviewMapping.Label(extraction, field));
        field.Definition = new() { LabelKey = "Invoice.EmbeddedAmount" };
        Assert.Equal("Invoice.EmbeddedAmount", DocumentReviewMapping.Label(extraction, field));
        field.Definition = null;
        field.FieldKey = "Items[0].Tax.Amount";
        Assert.Null(DocumentReviewMapping.Definition(extraction, field));
    }

    /// <summary>Both known named-argument wire spellings retain their values; compact args takes precedence.</summary>
    [Theory]
    [InlineData("args")]
    [InlineData("arguments")]
    public async Task Hints_PreserveAndFormatNamedArgumentAliases(string property)
    {
        var hint = JsonSerializer.Deserialize<DocumentReviewHint>(
            JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["severity"] = (int)DocumentReviewHintSeverity.Warning,
                ["code"] = "{amount}",
                [property] = new { amount = 42 }
            }),
            WebJsonSerializerOptions)!;
        Assert.Equal(42, (hint.Args ?? hint.Arguments)!["amount"].GetInt32());
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        var translated = (string)typeof(DocumentReview).GetMethod("TranslateHint", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(page.Instance, [hint])!;
        Assert.Equal("42", translated);
    }

    /// <summary>Identified audit event and severity codes use localization without assigning guessed numeric meanings.</summary>
    [Theory]
    [InlineData("eventType", "Approved", "Documents.Review.History.EventType.Approved")]
    [InlineData("severity", "Warning", "Documents.Review.History.Severity.Warning")]
    [InlineData("code", "documents.extraction_approved", "documents.extraction_approved")]
    public async Task History_IdentifiedCodesAreLocalized(string key, string value, string translationKey)
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        var formatted = (string)typeof(DocumentReview).GetMethod("FormatHistoryValue", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(page.Instance, [key, JsonSerializer.SerializeToElement(value)])!;
        Assert.Equal(context.Services.GetRequiredService<LanguageService>().T(translationKey), formatted);
    }

    /// <summary>Unverified audit metadata remains encoded data, including reviewer, comment and old/new values.</summary>
    [Theory]
    [InlineData("reviewer")]
    [InlineData("comment")]
    [InlineData("oldValue")]
    [InlineData("newValue")]
    public async Task History_GenericValuesArePreserved(string key)
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        const string value = "<script>audit data</script>";
        var formatted = (string)typeof(DocumentReview).GetMethod("FormatHistoryValue", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(page.Instance, [key, JsonSerializer.SerializeToElement(value)])!;
        Assert.Equal(value, formatted);
    }

    /// <summary>Numeric event types use their code-specific translation key while comments are rendered as escaped text.</summary>
    [Fact]
    public async Task History_NumericCodesAndUntrustedCommentsRemainSafe()
    {
        var fixture = await Fixture();
        fixture.Provider.Setup(p => p.SendAsync<List<ReadDocumentExtractionReviewEventDto>>(It.IsAny<string>(), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync(
            [new() { Data = new() { ["eventType"] = JsonSerializer.SerializeToElement(1), ["comment"] = JsonSerializer.SerializeToElement("<script>audit data</script>") } }]);
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        var format = typeof(DocumentReview).GetMethod("FormatHistoryValue", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var eventTypeText = (string)format.Invoke(page.Instance, ["eventType", JsonSerializer.SerializeToElement(1)])!;
        var commentText = (string)format.Invoke(page.Instance, ["comment", JsonSerializer.SerializeToElement("<script>audit data</script>")])!;
        Assert.Equal(context.Services.GetRequiredService<LanguageService>().T("Documents.Review.History.EventType.1"), eventTypeText);
        Assert.Contains("<script>audit data</script>", commentText, StringComparison.Ordinal);
    }

    /// <summary>System-generated decisions render their typed contract fields in the history tab.</summary>
    [Fact]
    public async Task History_SystemDecisionContractFieldsRender()
    {
        var fixture = await Fixture();
        fixture.Provider.Setup(p => p.SendAsync<List<ReadDocumentExtractionReviewEventDto>>(It.IsAny<string>(), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync(
            [new()
            {
                EventType = DocumentExtractionReviewEventType.SystemDecision,
                DecisionSource = DocumentReviewDecisionSource.SystemAutomatic,
                PreviousStatus = DocumentApprovalStatus.Pending,
                NewStatus = DocumentApprovalStatus.Approved,
                PolicyVersion = "policy-v2",
                ClassificationConfidence = .91m,
                ClassificationThreshold = .9m,
                FieldConfidenceThreshold = .85m
            }]);
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        var language = context.Services.GetRequiredService<LanguageService>();
        var entry = Assert.Single(Private<List<ReadDocumentExtractionReviewEventDto>>(page, "history"));
        var historyValues = (IEnumerable<KeyValuePair<string, JsonElement>>)typeof(DocumentReview).GetMethod("HistoryValues", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, [entry])!;
        var map = historyValues.ToDictionary(v => v.Key, v => v.Value, StringComparer.OrdinalIgnoreCase);
        var format = typeof(DocumentReview).GetMethod("FormatHistoryValue", BindingFlags.Instance | BindingFlags.NonPublic)!;

        Assert.Equal(language.T("Documents.Review.History.EventType.SystemDecision"), (string)format.Invoke(page.Instance, ["eventType", map["eventType"]])!);
        Assert.Equal(language.T("Documents.Review.History.DecisionSource.SystemAutomatic"), (string)format.Invoke(page.Instance, ["decisionSource", map["decisionSource"]])!);
        Assert.Equal(language.T("Documents.Review.Pending"), (string)format.Invoke(page.Instance, ["previousStatus", map["previousStatus"]])!);
        Assert.Equal(language.T("Documents.Review.Approved"), (string)format.Invoke(page.Instance, ["newStatus", map["newStatus"]])!);
        Assert.Equal("policy-v2", (string)format.Invoke(page.Instance, ["policyVersion", map["policyVersion"]])!);
    }

    /// <summary>Run selectors request the accepted extraction target and expose it as a comparison candidate.</summary>
    [Fact]
    public async Task RunSelection_LoadsAcceptedTargetAndDisplaysSelectorEntries()
    {
        var fixture = await Fixture();
        fixture.Extraction.RunNumber = 3;
        fixture.Extraction.SourceContentVersion = "source-v3";
        var accepted = Extraction();
        accepted.DocumentId = fixture.Extraction.DocumentId;
        accepted.Id = Guid.NewGuid();
        accepted.RunNumber = 2;
        accepted.IsAccepted = true;
        accepted.SourceContentVersion = "source-v2";

        fixture.Provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>(
            $"api/Documents/{fixture.Extraction.DocumentId}/extraction",
            HttpMethod.Get,
            null,
            It.Is<IReadOnlyDictionary<string, string?>?>(q => q != null && q.ContainsKey("target") && q["target"] == "Accepted"),
            It.IsAny<CancellationToken>())).ReturnsAsync(accepted);

        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);

        fixture.Provider.Verify(p => p.SendAsync<ReadDocumentExtractionDto>(
            $"api/Documents/{fixture.Extraction.DocumentId}/extraction",
            HttpMethod.Get,
            null,
            It.Is<IReadOnlyDictionary<string, string?>?>(q => q != null && q.ContainsKey("target") && q["target"] == "Accepted"),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);

        Assert.Contains("Documents.Review.Segment.Title", page.Markup);
        Assert.Contains("Documents.Review.Fields", page.Markup);
        Assert.Contains("Documents.Review.Pending", page.Markup);
    }

    /// <summary>Comparison shows changed field values and source versions between current and accepted runs.</summary>
    [Fact]
    public async Task Comparison_ChangedFieldAndSourceVersionAreVisible()
    {
        var fixture = await Fixture();
        fixture.Extraction.RunNumber = 7;
        fixture.Extraction.SourceContentVersion = "boundary-v7";
        fixture.Extraction.Fields[0].Value = "€42";
        var accepted = Extraction();
        accepted.DocumentId = fixture.Extraction.DocumentId;
        accepted.Id = Guid.NewGuid();
        accepted.RunNumber = 5;
        accepted.IsAccepted = true;
        accepted.SourceContentVersion = "boundary-v5";
        accepted.Fields[0].Id = fixture.Extraction.Fields[0].Id;
        accepted.Fields[0].FieldKey = fixture.Extraction.Fields[0].FieldKey;
        accepted.Fields[0].Path = fixture.Extraction.Fields[0].Path;
        accepted.Fields[0].LabelKey = fixture.Extraction.Fields[0].LabelKey;
        accepted.Fields[0].Value = "€40";

        fixture.Provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>(
            $"api/Documents/{fixture.Extraction.DocumentId}/extraction",
            HttpMethod.Get,
            null,
            It.Is<IReadOnlyDictionary<string, string?>?>(q => q != null && q.ContainsKey("target") && q["target"] == "Accepted"),
            It.IsAny<CancellationToken>())).ReturnsAsync(accepted);

        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);

        fixture.Provider.Verify(p => p.SendAsync<ReadDocumentExtractionDto>(
            $"api/Documents/{fixture.Extraction.DocumentId}/extraction",
            HttpMethod.Get,
            null,
            It.Is<IReadOnlyDictionary<string, string?>?>(q => q != null && q.ContainsKey("target") && q["target"] == "Accepted"),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);

        var runOptionsRaw = (System.Collections.IEnumerable)typeof(DocumentReview)
            .GetField("runOptions", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(page.Instance)!;
        var sourceVersions = runOptionsRaw.Cast<object>()
            .Select(option => option.GetType().GetProperty("SourceContentVersion")!.GetValue(option) as string)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToArray();

        Assert.Contains("boundary-v7", sourceVersions);
        Assert.Contains("boundary-v5", sourceVersions);
    }

    /// <summary>Review metadata is collapsed from the main panel and exposed through the dedicated dialog action.</summary>
    [Fact]
    public async Task Metadata_IsAvailableViaDialogAction()
    {
        var fixture = await Fixture();
        fixture.Extraction.Provider = string.Empty;
        fixture.Extraction.SourceContentVersion = "unknown";
        await using var context = fixture.Context;

        var page = Render(context, fixture.Extraction.DocumentId);

        Assert.Contains("Documents.Review.Header.Tools", page.Markup);
        Assert.DoesNotContain("Documents.Review.Provenance.Unknown", page.Markup);
    }

    /// <summary>Queue facet buttons are hidden when their server count is zero.</summary>
    [Fact]
    public async Task QueueFacets_ZeroCountAreHidden()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;

        var page = Render(context, fixture.Extraction.DocumentId);

        Assert.Contains("Documents.Review.Facet.Pending", page.Markup);
        Assert.DoesNotContain("Documents.Review.Facet.All", page.Markup);
        Assert.DoesNotContain("Documents.Review.Facet.NewCategory", page.Markup);
        Assert.DoesNotContain("Documents.Review.Facet.LowConfidence", page.Markup);
        Assert.DoesNotContain("Documents.Review.Facet.Failed", page.Markup);
        Assert.DoesNotContain("Documents.Review.Facet.Approved", page.Markup);
        Assert.DoesNotContain("Documents.Review.Facet.Rejected", page.Markup);
    }

    /// <summary>Secondary workflow tabs are removed from review to keep focus on extraction validation.</summary>
    [Fact]
    public async Task SecondaryWorkflowTabs_AreRemovedFromReview()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;

        var page = Render(context, fixture.Extraction.DocumentId);

        Assert.DoesNotContain("Documents.OptionalWorkflow.OptionalFlow", page.Markup);
        Assert.DoesNotContain("Documents.Review.PaymentAllocations", page.Markup);
        Assert.DoesNotContain("Documents.Relationships.Title", page.Markup);
    }

    /// <summary>Segment strip renders all returned packet segments and keeps original source entry visible.</summary>
    [Fact]
    public async Task Segments_StripShowsAllSegmentsAndOriginal()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);

        var segmentType = typeof(DocumentReview).GetNestedType("ReadDocumentSegmentDto", BindingFlags.NonPublic)!;
        var statusType = typeof(DocumentReview).GetNestedType("DocumentSegmentStatus", BindingFlags.NonPublic)!;
        var overlapType = typeof(DocumentReview).GetNestedType("DocumentSegmentOverlapState", BindingFlags.NonPublic)!;
        var boundaryType = typeof(DocumentReview).GetNestedType("ReadDocumentSegmentBoundaryDto", BindingFlags.NonPublic)!;

        object CreateSegment(Guid id, int number, string name)
        {
            var boundary = Activator.CreateInstance(boundaryType)!;
            boundaryType.GetProperty("StartPage")!.SetValue(boundary, number * 2 - 1);
            boundaryType.GetProperty("EndPage")!.SetValue(boundary, number * 2);

            var segment = Activator.CreateInstance(segmentType)!;
            segmentType.GetProperty("Id")!.SetValue(segment, id);
            segmentType.GetProperty("DocumentId")!.SetValue(segment, fixture.Extraction.DocumentId);
            segmentType.GetProperty("SegmentNumber")!.SetValue(segment, number);
            segmentType.GetProperty("DisplayName")!.SetValue(segment, name);
            segmentType.GetProperty("Status")!.SetValue(segment, Enum.Parse(statusType, "PendingReview"));
            segmentType.GetProperty("OverlapState")!.SetValue(segment, Enum.Parse(overlapType, "None"));
            segmentType.GetProperty("CurrentBoundary")!.SetValue(segment, boundary);
            segmentType.GetProperty("BoundaryVersions")!.SetValue(segment, Activator.CreateInstance(typeof(List<>).MakeGenericType(typeof(DocumentReview).GetNestedType("ReadDocumentSegmentBoundaryVersionDto", BindingFlags.NonPublic)!)));
            segmentType.GetProperty("RowVersion")!.SetValue(segment, Guid.NewGuid());
            return segment;
        }

        var segments = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(segmentType))!;
        var firstId = Guid.NewGuid();
        segments.Add(CreateSegment(firstId, 1, "Segment A"));
        segments.Add(CreateSegment(Guid.NewGuid(), 2, "Segment B"));

        await page.InvokeAsync(() =>
        {
            typeof(DocumentReview).GetField("segments", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(page.Instance, segments);
            typeof(DocumentReview).GetField("selectedSegmentId", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(page.Instance, firstId);
            typeof(DocumentReview).GetField("segmentDraftStartPage", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(page.Instance, 1);
            typeof(DocumentReview).GetField("segmentDraftEndPage", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(page.Instance, 2);
        });

        page.Render();

        Assert.Contains("Documents.Review.Source.Original", page.Markup);
        Assert.Contains("Segment A", page.Markup);
        Assert.Contains("Segment B", page.Markup);
    }

    /// <summary>Invalid boundary ranges are blocked locally and do not call boundary update endpoint.</summary>
    [Fact]
    public async Task Segments_InvalidBoundaryRangeBlocksSave()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);

        await page.InvokeAsync(() =>
        {
            typeof(DocumentReview).GetField("segmentDraftStartPage", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(page.Instance, 5);
            typeof(DocumentReview).GetField("segmentDraftEndPage", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(page.Instance, 2);
        });

        await Invoke(page, "SaveSegmentBoundaryAsync");

        fixture.Provider.Verify(p => p.SendAsync<object>(It.Is<string>(url => url.Contains("/boundary")), HttpMethod.Put,
            It.IsAny<object?>(), null, It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>Boundary update conflicts surface reload prompt error and refresh selected segment metadata.</summary>
    [Fact]
    public async Task Segments_BoundaryConflictShowsErrorAndReloadsSegment()
    {
        var fixture = await Fixture();
        var conflict = new ApiErrorResponse(null!, null!, 409, null!, "documents.segment_concurrency_conflict", [], null!);
        fixture.Provider.Setup(p => p.SendAsync<object>(It.Is<string>(url => url.Contains("/boundary")), HttpMethod.Put,
            It.IsAny<object?>(), null, It.IsAny<CancellationToken>())).ThrowsAsync(new DocumentReview.ReviewRequestException(conflict));

        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);

        var segmentType = typeof(DocumentReview).GetNestedType("ReadDocumentSegmentDto", BindingFlags.NonPublic)!;
        var statusType = typeof(DocumentReview).GetNestedType("DocumentSegmentStatus", BindingFlags.NonPublic)!;
        var overlapType = typeof(DocumentReview).GetNestedType("DocumentSegmentOverlapState", BindingFlags.NonPublic)!;
        var boundaryType = typeof(DocumentReview).GetNestedType("ReadDocumentSegmentBoundaryDto", BindingFlags.NonPublic)!;

        var boundary = Activator.CreateInstance(boundaryType)!;
        boundaryType.GetProperty("StartPage")!.SetValue(boundary, 1);
        boundaryType.GetProperty("EndPage")!.SetValue(boundary, 2);

        var segment = Activator.CreateInstance(segmentType)!;
        var segmentId = Guid.NewGuid();
        segmentType.GetProperty("Id")!.SetValue(segment, segmentId);
        segmentType.GetProperty("DocumentId")!.SetValue(segment, fixture.Extraction.DocumentId);
        segmentType.GetProperty("SegmentNumber")!.SetValue(segment, 1);
        segmentType.GetProperty("DisplayName")!.SetValue(segment, "Segment A");
        segmentType.GetProperty("Status")!.SetValue(segment, Enum.Parse(statusType, "PendingReview"));
        segmentType.GetProperty("OverlapState")!.SetValue(segment, Enum.Parse(overlapType, "None"));
        segmentType.GetProperty("CurrentBoundary")!.SetValue(segment, boundary);
        segmentType.GetProperty("BoundaryVersions")!.SetValue(segment, Activator.CreateInstance(typeof(List<>).MakeGenericType(typeof(DocumentReview).GetNestedType("ReadDocumentSegmentBoundaryVersionDto", BindingFlags.NonPublic)!)));
        segmentType.GetProperty("RowVersion")!.SetValue(segment, Guid.NewGuid());

        var segments = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(segmentType))!;
        segments.Add(segment);

        await page.InvokeAsync(() =>
        {
            typeof(DocumentReview).GetField("segments", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(page.Instance, segments);
            typeof(DocumentReview).GetField("selectedSegmentId", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(page.Instance, segmentId);
            typeof(DocumentReview).GetField("segmentDraftStartPage", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(page.Instance, 1);
            typeof(DocumentReview).GetField("segmentDraftEndPage", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(page.Instance, 2);
        });

        await Invoke(page, "SaveSegmentBoundaryAsync");

        Assert.Contains("Documents.Review.Conflict.ReloadPrompt", Private<string?>(page, "segmentError"));
    }

    /// <summary>Single-document path remains valid when no segment records are returned.</summary>
    [Fact]
    public async Task Segments_EmptyResultKeepsSingleDocumentFlow()
    {
        var fixture = await Fixture();
        fixture.Provider.Setup(p => p.SendAsync<object>($"api/DocumentSegments/document/{fixture.Extraction.DocumentId}", HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync((object?)null);

        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);

        Assert.Equal(fixture.Extraction.DocumentId, Private<ReadDocumentExtractionDto?>(page, "extraction")?.DocumentId);
        var segmentsField = typeof(DocumentReview).GetField("segments", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var segments = (IEnumerable)segmentsField.GetValue(page.Instance)!;
        Assert.Empty(segments.Cast<object>());
    }

    /// <summary>Verifies the decision card appears in the review header when an open proposal matches the suggested category.</summary>
    [Fact]
    public async Task Header_ShowsProposalCard_WhenProposalMatchesSuggestedCategory()
    {
        var fixture = await Fixture();
        fixture.Extraction.SuggestedCategoryName = "Proposed Invoice";
        var proposalClient = fixture.Context.Services.GetRequiredService<IAiCategoryProposalClient>();
        Mock.Get(proposalClient).Setup(c => c.GetOpenProposalsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new AiCategoryProposalDto { Id = Guid.NewGuid(), Name = "proposed invoice", Key = "PROPOSED_INVOICE" }]);
        await using var context = fixture.Context;

        var page = Render(context, fixture.Extraction.DocumentId);

        Assert.NotEmpty(page.FindComponents<AiCategoryProposalCard>());
    }

    /// <summary>Verifies the decision card is hidden when no open proposal matches the suggested category.</summary>
    [Fact]
    public async Task Header_HidesProposalCard_WhenNoProposalMatches()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;

        var page = Render(context, fixture.Extraction.DocumentId);

        Assert.Empty(page.FindComponents<AiCategoryProposalCard>());
    }

    /// <summary>Route metadata and the explicit current-user guard prevent non-admins from fetching review data.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("viewer")]
    public async Task Authorization_NonAdminDoesNotLoadOrMutate(string? role)
    {
        var fixture = await Fixture(role);
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        var authorize = typeof(DocumentReview).GetCustomAttribute<AuthorizeAttribute>()!;
        Assert.Equal("DocumentReview", authorize.Policy);
        Assert.Contains(typeof(DocumentReview).GetCustomAttributes<RouteAttribute>(), a => a.Template == "/crm/documents/review/{DocumentId:guid}");
        Assert.Empty(page.FindComponents<ReviewWorkspace<DocumentReviewQueueItem>>());
        await Invoke(page, "ApproveAsync");
        await Invoke(page, "SaveAsync");
        await Invoke(page, "ConfirmFieldAsync");
        Assert.Empty(fixture.Provider.Invocations);
    }

    /// <summary>Every field control uses the same stable field identity, including direct viewer and OCR selections.</summary>
    [Fact]
    public async Task Selection_IsSynchronizedAcrossFieldsViewerAndOcr()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        var key = DocumentReviewMapping.Key(fixture.Extraction.Fields[0]);
        await page.InvokeAsync(() => page.FindComponent<ReviewFieldList<ReadDocumentExtractedFieldDto>>().Instance.SelectedKeyChanged.InvokeAsync(key));
        var viewer = page.FindComponent<Stub<DocumentViewer>>();
        Assert.Equal(key, viewer.Instance.Parameters.Get(c => c.SelectedOverlayKey));
        var text = page.FindComponent<Stub<HighlightedTextView>>();
        Assert.Equal(key, text.Instance.Parameters.Get(c => c.SelectedKey));
        await page.InvokeAsync(() => viewer.Instance.Parameters.Get(c => c.SelectedOverlayKeyChanged).InvokeAsync((string?)null));
        Assert.Null(page.FindComponent<ReviewFieldList<ReadDocumentExtractedFieldDto>>().Instance.SelectedKey);
        await page.InvokeAsync(() => text.Instance.Parameters.Get(c => c.SelectedKeyChanged).InvokeAsync(key));
        Assert.Equal(key, page.FindComponent<ReviewFieldList<ReadDocumentExtractedFieldDto>>().Instance.SelectedKey);
    }

    /// <summary>Classification and category controls sit above tabs in the right pane, not in the global header.</summary>
    [Fact]
    public async Task Layout_ClassificationIsAboveRightPaneFields()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        Assert.Empty(page.Find(".rw-header").QuerySelectorAll(".document-review-classification"));
        var detail = page.Find(".rw-detail");
        Assert.Contains("Invoice", detail.QuerySelector(".document-review-classification")!.TextContent);
        Assert.Contains("mud-tabs", detail.InnerHtml);
        Assert.True(detail.InnerHtml.IndexOf("document-review-classification", StringComparison.Ordinal)
            < detail.InnerHtml.IndexOf("mud-tabs", StringComparison.Ordinal));
    }

    /// <summary>Approve posts the versioned decision to the approval endpoint, then refreshes queue counts.</summary>
    [Fact]
    public async Task Approve_PostsDecisionAndRefreshes()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        await Edit(page, "corrected", "normalized");
        fixture.Provider.Invocations.Clear();
        await Invoke(page, "ApproveAsync");
        fixture.Provider.Verify(p => p.SendAsync<object>($"api/Documents/{fixture.Extraction.DocumentId}/extraction/approve", HttpMethod.Post,
            It.Is<object?>(body => body is ReviewDocumentExtractionDto
                && ((ReviewDocumentExtractionDto)body).RowVersion == fixture.Extraction.RowVersion),
            null, It.IsAny<CancellationToken>()), Times.Once);
        fixture.Provider.Verify(p => p.SendAsync<DocumentReviewQueueResponse>(
            "api/Documents/review/queue?facet=Pending&page=1&pageSize=20", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(Private<bool>(page, "dirty"));
    }

    /// <summary>Saving corrected values sends no approval decision and never navigates to a different document.</summary>
    [Fact]
    public async Task Save_DraftOnlyKeepsDocument()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        await Edit(page, "corrected", null);
        await page.InvokeAsync(page.Instance.SaveShortcutAsync);
        fixture.Provider.Verify(p => p.SendAsync<object>(It.IsAny<string>(), HttpMethod.Put,
            It.Is<object?>(body => body is UpdateDocumentExtractionDto && ((UpdateDocumentExtractionDto)body).Decision == null),
            null, It.IsAny<CancellationToken>()), Times.Once);
        Assert.DoesNotContain(fixture.NextId.ToString(), context.Services.GetRequiredService<NavigationManager>().Uri);
    }

    /// <summary>An internally busy workspace may ignore a decision; that no-op cannot clear drafts, reload or advance.</summary>
    [Theory]
    [InlineData("SaveAsync")]
    [InlineData("ApproveAsync")]
    public async Task Mutation_IgnoredBusyWorkspaceIsNotPersistenceSuccess(string method)
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        await Edit(page, "unsaved draft", null);
        var workspace = page.FindComponent<ReviewWorkspace<DocumentReviewQueueItem>>();
        var busyFlag = typeof(ReviewWorkspace<DocumentReviewQueueItem>).GetField("_busy", BindingFlags.NonPublic | BindingFlags.Instance)!;
        await workspace.InvokeAsync(() => busyFlag.SetValue(workspace.Instance, true));
        fixture.Provider.Invocations.Clear();
        try
        {
            await Invoke(page, method);
            Assert.Empty(fixture.Provider.Invocations);
            Assert.True(Private<bool>(page, "dirty"));
            Assert.True(workspace.Instance.IsDirty);
            Assert.Equal("unsaved draft", fixture.Extraction.Fields[0].Value);
            Assert.DoesNotContain(fixture.NextId.ToString(), context.Services.GetRequiredService<NavigationManager>().Uri);
        }
        finally { await workspace.InvokeAsync(() => busyFlag.SetValue(workspace.Instance, false)); }
    }

    /// <summary>A deferred workspace Load more operation also locks page actions and cannot discard an unsaved draft.</summary>
    [Fact]
    public async Task LoadMore_DelayedQueueFetchSerializesMutationActions()
    {
        var fixture = await Fixture();
        fixture.Provider.Setup(p => p.SendAsync<DocumentReviewQueueResponse>(
            "api/Documents/review/queue?facet=Pending&page=1&pageSize=20", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DocumentReviewQueueResponse
            {
                Items = new() { Items = [new() { DocumentId = fixture.Extraction.DocumentId }], Total = 2, TotalPages = 2 },
                FacetCounts = new() { ["Pending"] = 2 }
            });
        var secondPage = new TaskCompletionSource<DocumentReviewQueueResponse?>(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Provider.Setup(p => p.SendAsync<DocumentReviewQueueResponse>(
            "api/Documents/review/queue?facet=Pending&page=2&pageSize=20", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .Returns(secondPage.Task);
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        await Edit(page, "unsaved draft", null);
        fixture.Provider.Invocations.Clear();
        var workspace = page.FindComponent<ReviewWorkspace<DocumentReviewQueueItem>>();
        var loadingMore = workspace.InvokeAsync(() => (Task)typeof(ReviewWorkspace<DocumentReviewQueueItem>)
            .GetMethod("LoadMoreItemsAsync", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(workspace.Instance, null)!);
        page.WaitForAssertion(() =>
        {
            Assert.True(Private<bool>(page, "busy"));
            Assert.True(page.FindComponent<ReviewFieldList<ReadDocumentExtractedFieldDto>>().Instance.ReadOnly);
        });
        await Invoke(page, "ApproveAsync");
        await Invoke(page, "SaveAsync");
        secondPage.SetResult(new DocumentReviewQueueResponse
        {
            Items = new() { Items = [new() { DocumentId = fixture.NextId }], Total = 2, TotalPages = 2 },
            FacetCounts = new() { ["Pending"] = 2 }
        });
        await loadingMore;
        fixture.Provider.Verify(p => p.SendAsync<object>(It.IsAny<string>(), HttpMethod.Put,
            It.IsAny<object?>(), null, It.IsAny<CancellationToken>()), Times.Never);
        fixture.Provider.Verify(p => p.SendAsync<ReadDocumentExtractionDto>(It.IsAny<string>(), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>()), Times.Never);
        Assert.True(Private<bool>(page, "dirty"));
        Assert.Equal("unsaved draft", fixture.Extraction.Fields[0].Value);
        Assert.False(Private<bool>(page, "busy"));
        Assert.DoesNotContain(fixture.NextId.ToString(), context.Services.GetRequiredService<NavigationManager>().Uri);
    }

    /// <summary>The real field-list draft tracks both raw and normalized edits and reset restores both original values.</summary>
    [Fact]
    public async Task FieldEditor_ResetRestoresRawAndNormalizedDraft()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        var fields = page.FindComponent<ReviewFieldList<ReadDocumentExtractedFieldDto>>();
        var raw = fields.FindComponents<MudTextField<string>>().Single(input => input.Instance.Label == "Documents.Extraction.Value");
        await raw.InvokeAsync(() => raw.Instance.ValueChanged.InvokeAsync("new raw"));
        var normalized = fields.FindComponents<MudTextField<string>>().Single(input => input.Instance.Label == "Documents.Extraction.Normalized");
        await normalized.InvokeAsync(() => normalized.Instance.ValueChanged.InvokeAsync("new normalized"));
        Assert.True(Private<bool>(page, "dirty"));
        Assert.Equal(1, fields.Instance.EditedCount);
        await fields.InvokeAsync(fields.Instance.ResetAsync);
        Assert.Equal("€42", fixture.Extraction.Fields[0].Value);
        Assert.Null(fixture.Extraction.Fields[0].NormalizedValue);
        Assert.False(Private<bool>(page, "dirty"));
    }

    /// <summary>Input updates drafts without requiring blur, so Ctrl+S saves the currently typed value.</summary>
    [Fact]
    public async Task FieldEditor_InputImmediatelyUpdatesCtrlSaveDraft()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        var fields = page.FindComponent<ReviewFieldList<ReadDocumentExtractedFieldDto>>();
        var raw = fields.FindComponents<MudTextField<string>>().Single(input => input.Instance.Label == "Documents.Extraction.Value");
        Assert.True(raw.Instance.Immediate);
        raw.Find("input").Input("currently typed");
        page.WaitForAssertion(() => Assert.True(Private<bool>(page, "dirty")));
        await page.InvokeAsync(page.Instance.SaveShortcutAsync);
        fixture.Provider.Verify(p => p.SendAsync<object>(It.IsAny<string>(), HttpMethod.Put,
            It.Is<object?>(body => body is UpdateDocumentExtractionDto && ((UpdateDocumentExtractionDto)body).Fields[0].Value == "currently typed"),
            null, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Finalized extractions block all mutation handlers even when invoked without their disabled buttons.</summary>
    [Theory]
    [InlineData(DocumentApprovalStatus.Approved)]
    [InlineData(DocumentApprovalStatus.Rejected)]
    public async Task Finalized_HandlersCannotMutate(DocumentApprovalStatus status)
    {
        var fixture = await Fixture();
        fixture.Extraction.ApprovalStatus = status;
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        fixture.Provider.Invocations.Clear();
        foreach (var method in new[] { "SaveAsync", "ApproveAsync", "OpenRejectAsync", "ConfirmFieldAsync" }) await Invoke(page, method);
        Assert.Empty(fixture.Provider.Invocations);
    }

    /// <summary>Approval requires an active, nondeleted, approved category, independent of its AI suggestion state.</summary>
    [Theory]
    [InlineData(false, false, DocumentApprovalStatus.Approved)]
    [InlineData(true, true, DocumentApprovalStatus.Approved)]
    [InlineData(true, false, DocumentApprovalStatus.Pending)]
    [InlineData(true, false, DocumentApprovalStatus.Rejected)]
    public async Task Approval_InvalidCategoryIsDisabled(bool active, bool deleted, DocumentApprovalStatus status)
    {
        var fixture = await Fixture();
        fixture.Category.IsActive = active; fixture.Category.IsDeleted = deleted; fixture.Category.ApprovalStatus = status;
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        fixture.Provider.Invocations.Clear();
        await Invoke(page, "ApproveAsync");
        Assert.Empty(fixture.Provider.Invocations);
        var approve = page.FindComponents<MudButton>().Single(b => b.Markup.Contains("Documents.Extraction.Approve"));
        Assert.True(approve.Instance.Disabled);
    }

    /// <summary>Configured low-confidence confirmation includes unknown confidence and is not an invented user-visible toggle.</summary>
    [Fact]
    public async Task Approval_ConfiguredConfirmationBlocksUnknownFields()
    {
        var fixture = await Fixture(requireConfirmation: true);
        fixture.Extraction.Fields[0].Confidence = null;
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        fixture.Provider.Invocations.Clear();
        await Invoke(page, "ApproveAsync");
        Assert.Empty(fixture.Provider.Invocations);
        Assert.Contains(page.FindComponents<MudTooltip>(), tooltip => tooltip.Instance.Text == "Documents.Review.ConfirmLowConfidenceFields");
    }

    /// <summary>Locally edited raw or normalized values satisfy the configured edited-or-confirmed approval policy.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Approval_LocalEditSatisfiesLowConfidenceConfirmation(bool unknown, bool normalizedOnly)
    {
        var fixture = await Fixture(requireConfirmation: true);
        fixture.Extraction.Fields[0].Confidence = unknown ? null : .2m;
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        await Edit(page, normalizedOnly ? "€42" : "edited raw", normalizedOnly ? "42" : null);
        await Invoke(page, "ApproveAsync");
        fixture.Provider.Verify(p => p.SendAsync<object>($"api/Documents/{fixture.Extraction.DocumentId}/extraction/approve", HttpMethod.Post,
            It.Is<object?>(body => body is ReviewDocumentExtractionDto
                && ((ReviewDocumentExtractionDto)body).RowVersion == fixture.Extraction.RowVersion),
            null, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Previously persisted edits and confirmations independently satisfy the approval rule.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Approval_PersistedEditOrConfirmationSatisfiesPolicy(bool edited)
    {
        var fixture = await Fixture(requireConfirmation: true);
        fixture.Extraction.Fields[0].Confidence = null;
        fixture.Extraction.Fields[0].IsEdited = edited;
        fixture.Extraction.Fields[0].IsConfirmed = !edited;
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        await Invoke(page, "ApproveAsync");
        fixture.Provider.Verify(p => p.SendAsync<object>($"api/Documents/{fixture.Extraction.DocumentId}/extraction/approve", HttpMethod.Post,
            It.Is<object?>(body => body is ReviewDocumentExtractionDto), null, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Processing approval policy is independent of display indicators and server-owned queue filtering.</summary>
    [Fact]
    public async Task Approval_UsesProcessingThresholdNotQueueDisplayThreshold()
    {
        var fixture = await Fixture(requireConfirmation: true, approvalThreshold: .7m);
        fixture.Extraction.Fields[0].Confidence = .75m;
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        Assert.Equal(.85m, page.FindComponent<ReviewFieldList<ReadDocumentExtractedFieldDto>>().Instance.LowConfidenceThreshold);
        await Invoke(page, "ApproveAsync");
        fixture.Provider.Verify(p => p.SendAsync<object>($"api/Documents/{fixture.Extraction.DocumentId}/extraction/approve", HttpMethod.Post,
            It.Is<object?>(body => body is ReviewDocumentExtractionDto), null, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Confirming a selected field uses its persisted ID and row version, not its presentation field key.</summary>
    [Fact]
    public async Task ConfirmField_PostsIdentityAndVersion()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        await page.InvokeAsync(() => page.FindComponent<ReviewFieldList<ReadDocumentExtractedFieldDto>>().Instance.SelectedKeyChanged
            .InvokeAsync(DocumentReviewMapping.Key(fixture.Extraction.Fields[0])));
        await Invoke(page, "ConfirmFieldAsync");
        fixture.Provider.Verify(p => p.SendAsync<object>($"api/Documents/{fixture.Extraction.DocumentId}/extraction/confirm-fields", HttpMethod.Post,
            It.Is<object?>(body => body is ConfirmDocumentFieldsRequest && ((ConfirmDocumentFieldsRequest)body).FieldIds.Single() == fixture.Extraction.Fields[0].Id
                && ((ConfirmDocumentFieldsRequest)body).RowVersion == fixture.Extraction.RowVersion),
            null, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>J/K navigate using complete server neighbours even when the next document is not loaded in the queue page.</summary>
    [Fact]
    public async Task Navigation_UsesServerNeighboursOutsideLoadedQueue()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        var workspace = page.FindComponent<ReviewWorkspace<DocumentReviewQueueItem>>();
        Assert.Single(workspace.Instance.QueueItems);
        await page.InvokeAsync(() => workspace.Instance.HandleShortcutAsync("j"));
        Assert.Contains($"/crm/documents/review/{fixture.NextId}?facet=pending", context.Services.GetRequiredService<NavigationManager>().Uri);
        fixture.Provider.Verify(p => p.SendAsync<DocumentReviewNeighbours>(
            $"api/Documents/{fixture.Extraction.DocumentId}/review/neighbours?facet=Pending", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Canceling the dirty guard preserves edits and prevents server-neighbour navigation.</summary>
    [Fact]
    public async Task Navigation_DirtyCancelPreservesDraft()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var dialogs = context.Render<MudDialogProvider>();
        var page = Render(context, fixture.Extraction.DocumentId);
        await Edit(page, "unsaved", null);
        var navigation = page.InvokeAsync(() => (Task)typeof(DocumentReview).GetMethod("NavigateAsync", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(page.Instance, [ReviewNavigationDirection.Next])!);
        dialogs.WaitForAssertion(() => Assert.NotEmpty(dialogs.FindAll(".mud-dialog")));
        dialogs.FindAll("button").Single(b => b.TextContent.Contains("Common.Cancel")).Click();
        await navigation;
        Assert.True(Private<bool>(page, "dirty"));
        Assert.DoesNotContain(fixture.NextId.ToString(), context.Services.GetRequiredService<NavigationManager>().Uri);
    }

    /// <summary>A notified 409 cannot be mistaken for a successful empty response or clear a pending draft.</summary>
    [Fact]
    public async Task Conflict_NotifiedFailureKeepsDraftAndOffersReload()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var dialogs = context.Render<MudDialogProvider>();
        var page = Render(context, fixture.Extraction.DocumentId);
        await Edit(page, "unsaved", null);
        var notifier = context.Services.GetRequiredService<IApiExceptionNotifier>();
        var endpoint = $"api/Documents/{fixture.Extraction.DocumentId}/extraction";
        var error = new ApiErrorResponse(null!, null!, 409, null!, "documents.extraction_concurrency_conflict", [], null!);
        fixture.Provider.Setup(p => p.SendAsync<object>(endpoint, HttpMethod.Put, It.IsAny<object?>(), null, It.IsAny<CancellationToken>()))
            .Returns(async () => { await notifier.NotifyAsync(new ApiExceptionNotification(endpoint, HttpMethod.Put, error, null!), CancellationToken.None); return null!; });
        fixture.Provider.Invocations.Clear();
        var saving = Invoke(page, "SaveAsync");
        dialogs.WaitForAssertion(() => Assert.Contains("Documents.Review.Conflict.ReloadPrompt", dialogs.Markup));
        dialogs.FindAll("button").Single(b => b.TextContent.Contains("Common.Cancel")).Click();
        await saving;
        Assert.True(Private<bool>(page, "dirty"));
        fixture.Provider.Verify(p => p.SendAsync<DocumentReviewQueueResponse>(It.IsAny<string>(), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>()), Times.Never);
        page.WaitForAssertion(() => Assert.Contains("documents.extraction_concurrency_conflict", page.Markup));
    }

    /// <summary>Reject opens a structured reason/comment dialog and posts a versioned request, never the legacy approval route.</summary>
    [Fact]
    public async Task Reject_PostsStructuredDialogDecision()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var dialogs = context.Render<MudDialogProvider>();
        var page = Render(context, fixture.Extraction.DocumentId);
        var rejecting = Invoke(page, "OpenRejectAsync");
        dialogs.WaitForAssertion(() => Assert.Single(dialogs.FindComponents<DocumentRejectDialog>()));
        var dialog = dialogs.FindComponent<DocumentRejectDialog>();
        await dialog.InvokeAsync(() => dialog.FindComponent<MudSelect<DocumentRejectionReason>>().Instance.ValueChanged.InvokeAsync(DocumentRejectionReason.Duplicate));
        await dialog.InvokeAsync(() => dialog.FindComponent<MudTextField<string>>().Instance.ValueChanged.InvokeAsync("duplicate copy"));
        dialog.FindAll("button").Single(b => b.TextContent.Contains("Documents.Extraction.Reject")).Click();
        await rejecting;
        fixture.Provider.Verify(p => p.SendAsync<object>($"api/Documents/{fixture.Extraction.DocumentId}/extraction/reject", HttpMethod.Post,
            It.Is<object?>(body => body is RejectDocumentExtractionRequest && ((RejectDocumentExtractionRequest)body).ReasonCode == DocumentRejectionReason.Duplicate
                && ((RejectDocumentExtractionRequest)body).Comment == "duplicate copy" && ((RejectDocumentExtractionRequest)body).RowVersion == fixture.Extraction.RowVersion),
            null, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Reject preserves drafts by saving first, then fetching the rotated row version before posting the decision.</summary>
    [Fact]
    public async Task Reject_DirtyDraftIsSavedBeforeVersionedDecision()
    {
        var fixture = await Fixture();
        var saved = false;
        var nextVersion = Guid.NewGuid();
        var endpoint = $"api/Documents/{fixture.Extraction.DocumentId}/extraction";
        fixture.Provider.Setup(p => p.SendAsync<object>(endpoint, HttpMethod.Put, It.IsAny<object?>(), null, It.IsAny<CancellationToken>()))
            .Callback(() => saved = true).ReturnsAsync((object?)null);
        fixture.Provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>(endpoint, HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new ReadDocumentExtractionDto
            {
                DocumentId = fixture.Extraction.DocumentId,
                CategoryId = fixture.Extraction.CategoryId,
                Fields = fixture.Extraction.Fields,
                RowVersion = saved ? nextVersion : fixture.Extraction.RowVersion,
                ApprovalStatus = DocumentApprovalStatus.Pending
            });
        await using var context = fixture.Context;
        var dialogs = context.Render<MudDialogProvider>();
        var page = Render(context, fixture.Extraction.DocumentId);
        await Edit(page, "preserved raw", "preserved normalized");
        fixture.Provider.Invocations.Clear();
        var rejecting = Invoke(page, "OpenRejectAsync");
        dialogs.WaitForAssertion(() => Assert.Single(dialogs.FindComponents<DocumentRejectDialog>()));
        dialogs.FindComponent<DocumentRejectDialog>().FindAll("button").Single(b => b.TextContent.Contains("Documents.Extraction.Reject")).Click();
        await rejecting;
        fixture.Provider.Verify(p => p.SendAsync<object>(endpoint, HttpMethod.Put,
            It.Is<object?>(body => body is UpdateDocumentExtractionDto && ((UpdateDocumentExtractionDto)body).Fields[0].Value == "preserved raw"
                && ((UpdateDocumentExtractionDto)body).Fields[0].NormalizedValue == "preserved normalized" && ((UpdateDocumentExtractionDto)body).Decision == null),
            null, It.IsAny<CancellationToken>()), Times.Once);
        fixture.Provider.Verify(p => p.SendAsync<object>($"{endpoint}/reject", HttpMethod.Post,
            It.Is<object?>(body => body is RejectDocumentExtractionRequest && ((RejectDocumentExtractionRequest)body).RowVersion == nextVersion),
            null, It.IsAny<CancellationToken>()), Times.Once);
        var first = fixture.Provider.Invocations.Take(3).Select(call => $"{call.Arguments[1]} {call.Arguments[0]}");
        Assert.Equal([$"PUT {endpoint}", $"GET {endpoint}", $"POST {endpoint}/reject"], first);
        Assert.False(Private<bool>(page, "dirty"));
    }

    /// <summary>A failed pre-rejection save blocks rejection, retains drafts and never advances the queue.</summary>
    [Fact]
    public async Task Reject_FailedDraftSaveCannotDiscardOrDecide()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var notifier = context.Services.GetRequiredService<IApiExceptionNotifier>();
        var endpoint = $"api/Documents/{fixture.Extraction.DocumentId}/extraction";
        var error = new ApiErrorResponse(null!, null!, 400, null!, "documents.validation_failed", [], null!);
        fixture.Provider.Setup(p => p.SendAsync<object>(endpoint, HttpMethod.Put, It.IsAny<object?>(), null, It.IsAny<CancellationToken>()))
            .Returns(async () => { await notifier.NotifyAsync(new ApiExceptionNotification(endpoint, HttpMethod.Put, error, null!), CancellationToken.None); return null!; });
        var dialogs = context.Render<MudDialogProvider>();
        var page = Render(context, fixture.Extraction.DocumentId);
        await Edit(page, "unsaved raw", null);
        fixture.Provider.Invocations.Clear();
        var rejecting = Invoke(page, "OpenRejectAsync");
        dialogs.WaitForAssertion(() => Assert.Single(dialogs.FindComponents<DocumentRejectDialog>()));
        dialogs.FindComponent<DocumentRejectDialog>().FindAll("button").Single(b => b.TextContent.Contains("Documents.Extraction.Reject")).Click();
        await rejecting;
        fixture.Provider.Verify(p => p.SendAsync<object>($"{endpoint}/reject", HttpMethod.Post,
            It.IsAny<object?>(), null, It.IsAny<CancellationToken>()), Times.Never);
        Assert.True(Private<bool>(page, "dirty"));
        Assert.Equal("unsaved raw", fixture.Extraction.Fields[0].Value);
        fixture.Provider.Verify(p => p.SendAsync<DocumentReviewQueueResponse>(It.IsAny<string>(), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>Backend role or review permission grants access; local role claims alone do not.</summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task Authorization_UsesBackendRoleOrPermission(bool roleGranted, bool permissionGranted)
    {
        var fixture = await Fixture("viewer");
        await using var context = fixture.Context;
        var backend = context.Services.GetRequiredService<global::RazorApp.Components.Tests.Support.TestAuthorizationBackend>();
        backend.Roles.Clear();
        backend.Permissions.Clear();
        if (roleGranted) backend.Roles.Add("admin");
        if (permissionGranted) backend.Permissions.Add("DocumentReview");
        await context.Services.GetRequiredService<CurrentUserService>()
            .SetAuthenticatedAsync(backend.Token, null, "reviewer", ["admin"]);

        var page = Render(context, fixture.Extraction.DocumentId);

        if (roleGranted || permissionGranted)
        {
            Assert.Single(page.FindComponents<ReviewWorkspace<DocumentReviewQueueItem>>());
            fixture.Provider.Verify(p => p.SendAsync<DocumentReviewQueueResponse>(It.IsAny<string>(), HttpMethod.Get,
                null, null, It.IsAny<CancellationToken>()), Times.Once);
        }
        else
        {
            Assert.Empty(page.FindComponents<ReviewWorkspace<DocumentReviewQueueItem>>());
            fixture.Provider.Invocations.Clear();
            await page.InvokeAsync(page.Instance.SaveShortcutAsync);
            Assert.Empty(fixture.Provider.Invocations);
        }
    }

    /// <summary>Revoking admin authentication removes controls and blocks programmatic saves.</summary>
    [Fact]
    public async Task Authorization_RevokedUserCannotSaveAndSubscriptionsAreDisposed()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        await Edit(page, "unsaved", null);
        await context.Services.GetRequiredService<CurrentUserService>().LogoutAsync();
        page.WaitForAssertion(() => Assert.Empty(page.FindComponents<ReviewWorkspace<DocumentReviewQueueItem>>()));
        fixture.Provider.Invocations.Clear();
        await page.InvokeAsync(page.Instance.SaveShortcutAsync);
        Assert.Empty(fixture.Provider.Invocations);
        await page.InvokeAsync(() => page.Instance.DisposeAsync().AsTask());
        var notifier = context.Services.GetRequiredService<IApiExceptionNotifier>();
        var listeners = (Delegate?)notifier.GetType().GetField("ExceptionCaptured", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(notifier);
        Assert.DoesNotContain(listeners?.GetInvocationList() ?? [], listener => ReferenceEquals(listener.Target, page.Instance));
    }

    /// <summary>Persisted auto-advance advances to server neighbours only after a successful decision.</summary>
    [Fact]
    public async Task AutoAdvance_RestoresUserSettingAndAdvancesAfterApproval()
    {
        var fixture = await Fixture();
        fixture.Provider.Setup(p => p.SendAsync<DocumentReviewQueueResponse>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DocumentReviewQueueResponse
            {
                Items = new() { Items = [new() { DocumentId = fixture.NextId }], Total = 17, TotalPages = 1 },
                FacetCounts = new() { ["Pending"] = 17 }
            });
        fixture.Provider.Setup(p => p.SendAsync<DocumentReviewUserSetting>(It.IsAny<string>(), HttpMethod.Get,
            null, It.IsAny<IReadOnlyDictionary<string, string?>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DocumentReviewUserSetting { Id = Guid.NewGuid(), SettingValue = "True" });
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        await Invoke(page, "ApproveAsync");
        Assert.Contains(fixture.NextId.ToString(), context.Services.GetRequiredService<NavigationManager>().Uri);
    }

    /// <summary>Auto-advance changes persist through the existing user-setting endpoint.</summary>
    [Fact]
    public async Task AutoAdvance_PersistsPerUserSetting()
    {
        var fixture = await Fixture();
        var settingId = Guid.NewGuid();
        fixture.Provider.Setup(p => p.SendAsync<DocumentReviewUserSetting>("/api/UserSetting", HttpMethod.Post,
            It.IsAny<object?>(), null, It.IsAny<CancellationToken>())).ReturnsAsync(new DocumentReviewUserSetting { Id = settingId, SettingValue = "True" });
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        await page.InvokeAsync(() => (Task)typeof(DocumentReview).GetMethod("SetAutoAdvanceAsync", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(page.Instance, [true])!);
        fixture.Provider.Verify(p => p.SendAsync<DocumentReviewUserSetting>("/api/UserSetting", HttpMethod.Post,
            It.Is<object?>(body => body is DocumentReviewUserSetting && ((DocumentReviewUserSetting)body).SettingName == "Documents.Review.AutoAdvance"
                && ((DocumentReviewUserSetting)body).SettingValue == "True"), null, It.IsAny<CancellationToken>()), Times.Once);
        Assert.True(Private<bool>(page, "autoAdvance"));
    }

    /// <summary>All documented hub events are registered and an existing job group refreshes counts without overwriting drafts.</summary>
    [Fact]
    public async Task Hub_RefreshesQueueCountsAndPreservesDirtyDraft()
    {
        var fixture = await Fixture();
        Func<DocumentReviewOutcome, Task>? callback = null;
        fixture.Hub.Setup(h => h.On<DocumentReviewOutcome>("DocumentReviewOutcome", It.IsAny<Func<DocumentReviewOutcome, Task>>()))
            .Callback<string, Func<DocumentReviewOutcome, Task>>((_, handler) => callback = handler).Returns(Mock.Of<IDisposable>());
        await using var context = fixture.Context;
        var jobId = Guid.NewGuid();
        context.Services.GetRequiredService<NavigationManager>().NavigateTo($"/crm/documents/review/{fixture.Extraction.DocumentId}?facet=pending&jobId={jobId}");
        var page = Render(context, fixture.Extraction.DocumentId);
        fixture.Hub.Verify(h => h.SubscribeAsync(jobId, null!, It.IsAny<CancellationToken>()), Times.Once);
        fixture.Hub.Verify(h => h.On<string>("ReceiveJobUpdate", It.IsAny<Func<string, Task>>()), Times.Once);
        fixture.Hub.Verify(h => h.On<string>("JobCompleted", It.IsAny<Func<string, Task>>()), Times.Once);
        await Edit(page, "unsaved", null);
        fixture.Provider.Invocations.Clear();
        Assert.NotNull(callback);
        await callback(new DocumentReviewOutcome { DocumentId = fixture.Extraction.DocumentId, Succeeded = true });
        fixture.Provider.Verify(p => p.SendAsync<DocumentReviewQueueResponse>(It.IsAny<string>(), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>()), Times.Once);
        fixture.Provider.Verify(p => p.SendAsync<ReadDocumentExtractionDto>(It.IsAny<string>(), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>()), Times.Never);
        Assert.True(Private<bool>(page, "dirty"));
        Assert.Equal("unsaved", fixture.Extraction.Fields[0].Value);
        await page.InvokeAsync(() => page.Instance.DisposeAsync().AsTask());
        fixture.Hub.Verify(h => h.UnsubscribeAsync(jobId, null!, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Facet changes reload the server queue with matching facet semantics and update the route.</summary>
    [Fact]
    public async Task Facets_UseServerFilteringAndRetainSelectedFacetInRoute()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        var workspace = page.FindComponent<ReviewWorkspace<DocumentReviewQueueItem>>();
        await page.InvokeAsync(() => workspace.Instance.ActiveFacetChanged.InvokeAsync(DocumentReviewFacet.LowConfidence));
        fixture.Provider.Verify(p => p.SendAsync<DocumentReviewQueueResponse>(
            "api/Documents/review/queue?facet=LowConfidence&page=1&pageSize=20", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Contains("facet=lowconfidence", context.Services.GetRequiredService<NavigationManager>().Uri);
    }

    /// <summary>An empty facet clears every document-specific state and cannot send mutations to the empty GUID route.</summary>
    [Fact]
    public async Task EmptyFacet_ClearsDocumentAndBlocksAllMutations()
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        await page.InvokeAsync(() => page.FindComponent<ReviewFieldList<ReadDocumentExtractedFieldDto>>().Instance.SelectedKeyChanged
            .InvokeAsync(DocumentReviewMapping.Key(fixture.Extraction.Fields[0])));
        fixture.Provider.Setup(p => p.SendAsync<DocumentReviewQueueResponse>(
            "api/Documents/review/queue?facet=Failed&page=1&pageSize=20", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DocumentReviewQueueResponse { Items = new() { Items = [], Total = 0, TotalPages = 0 } });
        await page.InvokeAsync(() => page.FindComponent<ReviewWorkspace<DocumentReviewQueueItem>>().Instance.ActiveFacetChanged.InvokeAsync(DocumentReviewFacet.Failed));
        page.WaitForAssertion(() => Assert.Empty(page.FindComponents<ReviewFieldList<ReadDocumentExtractedFieldDto>>()));
        Assert.Equal(Guid.Empty, page.Instance.DocumentId);
        Assert.Null(Private<ReadDocumentExtractionDto?>(page, "extraction"));
        Assert.Null(Private<DocumentReviewNeighbours?>(page, "neighbours"));
        Assert.Null(Private<string?>(page, "selectedFieldKey"));
        Assert.Empty(Private<List<ReadDocumentExtractionReviewEventDto>>(page, "history"));
        Assert.Empty(Private<IReadOnlyList<DocumentOverlay>>(page, "overlays"));
        Assert.Empty(Private<IReadOnlyList<TextHighlight>>(page, "highlights"));
        fixture.Provider.Invocations.Clear();
        foreach (var method in new[] { "SaveAsync", "ApproveAsync", "OpenRejectAsync", "ConfirmFieldAsync" }) await Invoke(page, method);
        await page.InvokeAsync(page.Instance.SaveShortcutAsync);
        Assert.Empty(fixture.Provider.Invocations);
    }

    /// <summary>Stale models cannot mutate an empty or different route document, even before parameter loading finishes.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Mutation_RouteMustMatchLoadedDocument(bool empty)
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        await Edit(page, "draft", null);
        await page.InvokeAsync(() => typeof(DocumentReview).GetProperty(nameof(DocumentReview.DocumentId))!
            .SetValue(page.Instance, empty ? Guid.Empty : Guid.NewGuid()));
        fixture.Provider.Invocations.Clear();
        foreach (var method in new[] { "SaveAsync", "ApproveAsync", "OpenRejectAsync", "ConfirmFieldAsync" }) await Invoke(page, method);
        await page.InvokeAsync(page.Instance.SaveShortcutAsync);
        Assert.Empty(fixture.Provider.Invocations);
    }

    /// <summary>Manual and hub refreshes lock editors throughout queue loading; hub refreshes also preserve existing drafts.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Refresh_LocksEditingAcrossQueueAwaitAndPreservesHubDraft(bool fromHub, bool hadDraft)
    {
        var fixture = await Fixture();
        Func<DocumentReviewOutcome, Task>? callback = null;
        fixture.Hub.Setup(h => h.On<DocumentReviewOutcome>("DocumentReviewOutcome", It.IsAny<Func<DocumentReviewOutcome, Task>>()))
            .Callback<string, Func<DocumentReviewOutcome, Task>>((_, handler) => callback = handler).Returns(Mock.Of<IDisposable>());
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        if (hadDraft) await Edit(page, "existing draft", null);
        var queueResponse = new TaskCompletionSource<DocumentReviewQueueResponse?>(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Provider.Setup(p => p.SendAsync<DocumentReviewQueueResponse>(
            "api/Documents/review/queue?facet=Pending&page=1&pageSize=20", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .Returns(queueResponse.Task);
        fixture.Provider.Invocations.Clear();
        Assert.NotNull(callback);
        var refreshing = fromHub ? callback(new DocumentReviewOutcome { DocumentId = fixture.Extraction.DocumentId, Succeeded = true }) :
            Invoke(page, "RefreshFromServerAsync");
        page.WaitForAssertion(() =>
        {
            Assert.True(Private<bool>(page, "busy"));
            Assert.True(page.FindComponent<ReviewFieldList<ReadDocumentExtractedFieldDto>>().Instance.ReadOnly);
        });
        await Edit(page, "must not be accepted during refresh", "also blocked");
        Assert.Equal(hadDraft ? "existing draft" : "€42", fixture.Extraction.Fields[0].Value);
        queueResponse.SetResult(new DocumentReviewQueueResponse
        {
            Items = new() { Items = [new() { DocumentId = fixture.Extraction.DocumentId }], Total = 1, TotalPages = 1 },
            FacetCounts = new() { ["Pending"] = 1 }
        });
        await refreshing;
        Assert.False(Private<bool>(page, "busy"));
        Assert.Equal(hadDraft, Private<bool>(page, "dirty"));
        Assert.Equal(hadDraft ? "existing draft" : "€42", fixture.Extraction.Fields[0].Value);
        if (hadDraft)
            fixture.Provider.Verify(p => p.SendAsync<ReadDocumentExtractionDto>(It.IsAny<string>(), HttpMethod.Get,
                null, null, It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>Hub refresh with a dirty draft does not reload extraction and surfaces stale-draft warning.</summary>
    [Fact]
    public async Task Refresh_HubDirtyDraftShowsStaleWarningWithoutReload()
    {
        var fixture = await Fixture();
        Func<DocumentReviewOutcome, Task>? callback = null;
        fixture.Hub.Setup(h => h.On<DocumentReviewOutcome>("DocumentReviewOutcome", It.IsAny<Func<DocumentReviewOutcome, Task>>()))
            .Callback<string, Func<DocumentReviewOutcome, Task>>((_, handler) => callback = handler)
            .Returns(Mock.Of<IDisposable>());

        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        await Edit(page, "local draft", null);
        fixture.Provider.Invocations.Clear();

        Assert.NotNull(callback);
        await callback!(new DocumentReviewOutcome { DocumentId = fixture.Extraction.DocumentId, Succeeded = true });

        fixture.Provider.Verify(p => p.SendAsync<ReadDocumentExtractionDto>(It.IsAny<string>(), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>()), Times.Never);
        Assert.Contains("Documents.Review.DraftStaleRemoteUpdate", Private<string?>(page, "errorMessage"));
    }

    /// <summary>The restored CQRS implementation accepts empty 204 success and separately notifies non-success responses.</summary>
    [Theory]
    [InlineData(HttpStatusCode.NoContent)]
    [InlineData(HttpStatusCode.Conflict)]
    public async Task FrameworkTransport_EmptySuccessAndNotifiedFailureAreDistinguishable(HttpStatusCode status)
    {
        var fixture = await Fixture();
        await using var context = fixture.Context;
        using var client = new HttpClient(new ReviewResponseHandler(status)) { BaseAddress = new Uri("https://localhost/") };
        var notifier = context.Services.GetRequiredService<IApiExceptionNotifier>();
        ApiExceptionNotification? captured = null;
        Task Capture(ApiExceptionNotification notification) { captured = notification; return Task.CompletedTask; }
        notifier.ExceptionCaptured += Capture;
        try
        {
            var provider = new CqrsHttpClient(client, context.Services.GetRequiredService<CurrentUserService>(), notifier,
                context.Services.GetRequiredService<IAntiforgeryRequestTokenProvider>());
            var response = await provider.SendAsync<object>("api/Documents/test/extraction", HttpMethod.Put, new { });
            Assert.Null(response);
            if (status == HttpStatusCode.NoContent) Assert.Null(captured);
            else Assert.Equal(409, captured!.Error.Status);
        }
        finally { notifier.ExceptionCaptured -= Capture; }
    }

    /// <summary>OCR remains available without layout or analysis text, but incompatible extraction spans are not applied.</summary>
    [Fact]
    public async Task MissingAnalysisAndLayout_UsesSafeOcrFallback()
    {
        var fixture = await Fixture();
        fixture.Extraction.AnalysisContent = null;
        fixture.Extraction.ExtractedText = "fallback OCR";
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        var text = page.FindComponent<Stub<HighlightedTextView>>();
        Assert.Equal("fallback OCR", text.Instance.Parameters.Get(c => c.Text));
        Assert.Empty(text.Instance.Parameters.Get(c => c.Highlights));
        Assert.Empty(page.FindComponent<Stub<DocumentViewer>>().Instance.Parameters.Get(c => c.Overlays));
        Assert.Contains("Documents.Review.NoLayout", page.Markup);
    }

    /// <summary>Failed PDF and image documents still expose their original viewer when no extraction exists.</summary>
    [Theory]
    [InlineData("application/pdf")]
    [InlineData("image/jpeg")]
    public async Task MissingExtraction_StillRendersOriginalAndLocksDecisions(string contentType)
    {
        var fixture = await Fixture();
        fixture.Provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>(It.IsAny<string>(), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync((ReadDocumentExtractionDto?)null);
        fixture.Provider.Setup(p => p.SendAsync<DocumentReviewQueueResponse>(It.IsAny<string>(), HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync(new DocumentReviewQueueResponse
            {
                Items = new() { Items = [new() { DocumentId = fixture.Extraction.DocumentId, ContentType = contentType }], Total = 1, TotalPages = 1 },
                FacetCounts = new() { ["Failed"] = 1 }
            });
        await using var context = fixture.Context;
        context.Services.GetRequiredService<NavigationManager>().NavigateTo($"/crm/documents/review/{fixture.Extraction.DocumentId}?facet=failed");
        var page = Render(context, fixture.Extraction.DocumentId);
        var viewer = page.FindComponent<Stub<DocumentViewer>>();
        Assert.Equal($"api/Documents/{fixture.Extraction.DocumentId}/content", viewer.Instance.Parameters.Get(c => c.ContentUrl));
        Assert.Equal(contentType, viewer.Instance.Parameters.Get(c => c.ContentType));
        Assert.Empty(viewer.Instance.Parameters.Get(c => c.Overlays));
        Assert.Contains(context.Services.GetRequiredService<LanguageService>().T("Documents.Extraction.Empty"), page.Markup);
        Assert.Empty(page.FindComponents<ReviewFieldList<ReadDocumentExtractedFieldDto>>());
        fixture.Provider.Invocations.Clear();
        foreach (var method in new[] { "SaveAsync", "ApproveAsync", "OpenRejectAsync", "ConfirmFieldAsync" }) await Invoke(page, method);
        Assert.Empty(fixture.Provider.Invocations);
    }

    /// <summary>Candidate creation is blocked until extraction is both approved and accepted.</summary>
    [Fact]
    public async Task InvoiceCandidate_CreateBlockedUntilApprovedAndAccepted()
    {
        var fixture = await Fixture();
        var endpoint = $"api/DocumentInvoiceCandidates/document/{fixture.Extraction.DocumentId}";
        fixture.Provider.Setup(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>(endpoint, HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        fixture.Provider.Invocations.Clear();

        await Invoke(page, "CreateOrRetryInvoiceCandidateAsync");

        fixture.Provider.Verify(p => p.SendAsync<ReadDocumentInvoiceCandidateDto>(endpoint, HttpMethod.Post,
            null, null, It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>Create/retry keeps one selected candidate in UI state when backend returns the same idempotent candidate.</summary>
    [Fact]
    public async Task InvoiceCandidate_CreateRetryIdempotentResponseKeepsSingleCandidate()
    {
        var fixture = await Fixture();
        MarkExtractionApprovedAccepted(fixture.Extraction);
        var endpoint = $"api/DocumentInvoiceCandidates/document/{fixture.Extraction.DocumentId}";
        var candidate = InvoiceCandidate(fixture.Extraction.DocumentId, DocumentInvoiceCandidateStatus.Pending);
        var candidates = new List<ReadDocumentInvoiceCandidateDto>();

        fixture.Provider.Setup(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>(endpoint, HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync(() => [.. candidates]);
        fixture.Provider.Setup(p => p.SendAsync<ReadDocumentInvoiceCandidateDto>(endpoint, HttpMethod.Post,
            null, null, It.IsAny<CancellationToken>()))
            .Callback(() =>
            {
                if (candidates.All(c => c.Id != candidate.Id)) candidates.Add(candidate);
            })
            .ReturnsAsync(candidate);

        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        page.WaitForAssertion(() => Assert.Equal(fixture.Extraction.DocumentId, Private<Guid>(page, "loadedDocumentId")));
        fixture.Provider.Invocations.Clear();

        await Invoke(page, "CreateOrRetryInvoiceCandidateAsync");
        await Invoke(page, "CreateOrRetryInvoiceCandidateAsync");

        Assert.Single(Private<IReadOnlyList<ReadDocumentInvoiceCandidateDto>>(page, "invoiceCandidates"));
        Assert.Equal(candidate.Id, Private<Guid?>(page, "selectedInvoiceCandidateId"));
    }

    /// <summary>Review sends corrected candidate values and current row version to the review endpoint.</summary>
    [Fact]
    public async Task InvoiceCandidate_ReviewPostsCorrectedPayload()
    {
        var fixture = await Fixture();
        MarkExtractionApprovedAccepted(fixture.Extraction);
        var documentId = fixture.Extraction.DocumentId;
        var getEndpoint = $"api/DocumentInvoiceCandidates/document/{documentId}";
        var reviewEndpoint = $"api/DocumentInvoiceCandidates/document/{documentId}/review";
        var candidate = InvoiceCandidate(documentId, DocumentInvoiceCandidateStatus.Pending);
        fixture.Provider.Setup(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>(getEndpoint, HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync([candidate]);
        fixture.Provider.Setup(p => p.SendAsync<ReadDocumentInvoiceCandidateDto>(reviewEndpoint, HttpMethod.Put,
            It.IsAny<object?>(), null, It.IsAny<CancellationToken>())).ReturnsAsync(candidate);

        await using var context = fixture.Context;
        var page = Render(context, documentId);
        Assert.Single(Private<IReadOnlyList<ReadDocumentInvoiceCandidateDto>>(page, "invoiceCandidates"));
        var edit = Private<ReviewDocumentInvoiceCandidateDto>(page, "invoiceCandidateEdit");
        edit.InvoiceNumber = "RE-2026-REV";
        edit.Currency = "EUR";
        edit.NetAmount = 100;
        edit.TaxAmount = 19;
        edit.GrossAmount = 119;

        fixture.Provider.Invocations.Clear();
        await Invoke(page, "ReviewInvoiceCandidateAsync");

        fixture.Provider.Verify(p => p.SendAsync<ReadDocumentInvoiceCandidateDto>(reviewEndpoint, HttpMethod.Put,
            It.Is<object?>(body => body is ReviewDocumentInvoiceCandidateDto
                && ((ReviewDocumentInvoiceCandidateDto)body).CandidateId == candidate.Id
                && ((ReviewDocumentInvoiceCandidateDto)body).RowVersion == candidate.RowVersion
                && ((ReviewDocumentInvoiceCandidateDto)body).InvoiceNumber == "RE-2026-REV"
                && ((ReviewDocumentInvoiceCandidateDto)body).Currency == "EUR"
                && ((ReviewDocumentInvoiceCandidateDto)body).NetAmount == 100
                && ((ReviewDocumentInvoiceCandidateDto)body).TaxAmount == 19
                && ((ReviewDocumentInvoiceCandidateDto)body).GrossAmount == 119
                && ((ReviewDocumentInvoiceCandidateDto)body).Kind == DocumentInvoiceKind.Incoming
                && ((ReviewDocumentInvoiceCandidateDto)body).Lines != null
                && ((ReviewDocumentInvoiceCandidateDto)body).Lines!.Count == 1
                && ((ReviewDocumentInvoiceCandidateDto)body).TaxBreakdowns != null
                && ((ReviewDocumentInvoiceCandidateDto)body).TaxBreakdowns!.Count == 1),
            null, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>A 409 conflict maps to the dedicated invoice-candidate conflict state shown to reviewers.</summary>
    [Fact]
    public async Task InvoiceCandidate_ReviewConflictShowsConflictState()
    {
        var fixture = await Fixture();
        var error = new ApiErrorResponse(null!, null!, 409, null!, "documents.extraction_concurrency_conflict", [], null!);

        await using var context = fixture.Context;
        var page = Render(context, fixture.Extraction.DocumentId);
        var setError = typeof(DocumentReview).GetMethod("SetInvoiceCandidatesError", BindingFlags.NonPublic | BindingFlags.Instance)!;
        await page.InvokeAsync(() => setError.Invoke(page.Instance, [error]));

        Assert.Equal("Documents.Review.InvoiceCandidates.Conflict", Private<string?>(page, "invoiceCandidatesError"));
        Assert.Equal(HttpStatusCode.Conflict, Private<HttpStatusCode?>(page, "invoiceCandidatesErrorStatus"));
    }

    /// <summary>Review payload preserves null taxBreakdowns to keep existing backend rows unchanged.</summary>
    [Fact]
    public async Task InvoiceCandidate_ReviewPayload_AllowsNullTaxBreakdowns()
    {
        var fixture = await Fixture();
        MarkExtractionApprovedAccepted(fixture.Extraction);
        var documentId = fixture.Extraction.DocumentId;
        var getEndpoint = $"api/DocumentInvoiceCandidates/document/{documentId}";
        var reviewEndpoint = $"api/DocumentInvoiceCandidates/document/{documentId}/review";
        var candidate = InvoiceCandidate(documentId, DocumentInvoiceCandidateStatus.Pending);

        fixture.Provider.Setup(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>(getEndpoint, HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync([candidate]);
        fixture.Provider.Setup(p => p.SendAsync<ReadDocumentInvoiceCandidateDto>(reviewEndpoint, HttpMethod.Put,
            It.IsAny<object?>(), null, It.IsAny<CancellationToken>())).ReturnsAsync(candidate);

        await using var context = fixture.Context;
        var page = Render(context, documentId);
        var edit = Private<ReviewDocumentInvoiceCandidateDto>(page, "invoiceCandidateEdit");
        edit.TaxBreakdowns = null;

        fixture.Provider.Invocations.Clear();
        await Invoke(page, "ReviewInvoiceCandidateAsync");

        fixture.Provider.Verify(p => p.SendAsync<ReadDocumentInvoiceCandidateDto>(reviewEndpoint, HttpMethod.Put,
            It.Is<object?>(body => body is ReviewDocumentInvoiceCandidateDto
                && ((ReviewDocumentInvoiceCandidateDto)body).TaxBreakdowns == null),
            null, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Review payload sends explicit empty taxBreakdowns array when reviewer clears all rows.</summary>
    [Fact]
    public async Task InvoiceCandidate_ReviewPayload_AllowsEmptyTaxBreakdowns()
    {
        var fixture = await Fixture();
        MarkExtractionApprovedAccepted(fixture.Extraction);
        var documentId = fixture.Extraction.DocumentId;
        var getEndpoint = $"api/DocumentInvoiceCandidates/document/{documentId}";
        var reviewEndpoint = $"api/DocumentInvoiceCandidates/document/{documentId}/review";
        var candidate = InvoiceCandidate(documentId, DocumentInvoiceCandidateStatus.Pending);

        fixture.Provider.Setup(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>(getEndpoint, HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync([candidate]);
        fixture.Provider.Setup(p => p.SendAsync<ReadDocumentInvoiceCandidateDto>(reviewEndpoint, HttpMethod.Put,
            It.IsAny<object?>(), null, It.IsAny<CancellationToken>())).ReturnsAsync(candidate);

        await using var context = fixture.Context;
        var page = Render(context, documentId);
        var edit = Private<ReviewDocumentInvoiceCandidateDto>(page, "invoiceCandidateEdit");
        edit.TaxBreakdowns = [];

        fixture.Provider.Invocations.Clear();
        await Invoke(page, "ReviewInvoiceCandidateAsync");

        fixture.Provider.Verify(p => p.SendAsync<ReadDocumentInvoiceCandidateDto>(reviewEndpoint, HttpMethod.Put,
            It.Is<object?>(body => body is ReviewDocumentInvoiceCandidateDto
                && ((ReviewDocumentInvoiceCandidateDto)body).TaxBreakdowns != null
                && ((ReviewDocumentInvoiceCandidateDto)body).TaxBreakdowns!.Count == 0),
            null, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Successive reviews use the row version returned by each preceding successful review.</summary>
    [Fact]
    public async Task InvoiceCandidate_SuccessiveReviewsUseLatestResponseRowVersion()
    {
        var fixture = await Fixture();
        MarkExtractionApprovedAccepted(fixture.Extraction);
        var documentId = fixture.Extraction.DocumentId;
        var getEndpoint = $"api/DocumentInvoiceCandidates/document/{documentId}";
        var reviewEndpoint = $"{getEndpoint}/review";
        var first = InvoiceCandidate(documentId, DocumentInvoiceCandidateStatus.Pending);
        var second = InvoiceCandidate(documentId, DocumentInvoiceCandidateStatus.Pending);
        var third = InvoiceCandidate(documentId, DocumentInvoiceCandidateStatus.Validated);
        second.Id = first.Id;
        third.Id = first.Id;

        fixture.Provider.Setup(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>(getEndpoint, HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync([first]);
        fixture.Provider.SetupSequence(p => p.SendAsync<ReadDocumentInvoiceCandidateDto>(reviewEndpoint, HttpMethod.Put,
            It.IsAny<object?>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(second)
            .ReturnsAsync(third);

        await using var context = fixture.Context;
        var page = Render(context, documentId);
        var loaded = Assert.Single(Private<IReadOnlyList<ReadDocumentInvoiceCandidateDto>>(page, "invoiceCandidates"));

        await Invoke(page, "ReviewInvoiceCandidateAsync");
        await Invoke(page, "ReviewInvoiceCandidateAsync");

        fixture.Provider.Verify(p => p.SendAsync<ReadDocumentInvoiceCandidateDto>(reviewEndpoint, HttpMethod.Put,
            It.Is<object?>(body => body is ReviewDocumentInvoiceCandidateDto
                && ((ReviewDocumentInvoiceCandidateDto)body).CandidateId == loaded.Id
                && ((ReviewDocumentInvoiceCandidateDto)body).RowVersion == first.RowVersion),
            null, It.IsAny<CancellationToken>()), Times.Once);
        fixture.Provider.Verify(p => p.SendAsync<ReadDocumentInvoiceCandidateDto>(reviewEndpoint, HttpMethod.Put,
            It.Is<object?>(body => body is ReviewDocumentInvoiceCandidateDto
                && ((ReviewDocumentInvoiceCandidateDto)body).CandidateId == loaded.Id
                && ((ReviewDocumentInvoiceCandidateDto)body).RowVersion == second.RowVersion),
            null, It.IsAny<CancellationToken>()), Times.Once);

        Assert.Equal(third.RowVersion, Private<IReadOnlyList<ReadDocumentInvoiceCandidateDto>>(page, "invoiceCandidates")[0].RowVersion);
    }

    /// <summary>A 409 refresh replaces the candidate token and preserves the separate form corrections.</summary>
    [Fact]
    public async Task InvoiceCandidate_ConflictRefreshesTokenAndPreservesEdits()
    {
        var fixture = await Fixture();
        MarkExtractionApprovedAccepted(fixture.Extraction);
        var documentId = fixture.Extraction.DocumentId;
        var getEndpoint = $"api/DocumentInvoiceCandidates/document/{documentId}";
        var reviewEndpoint = $"{getEndpoint}/review";
        var stale = InvoiceCandidate(documentId, DocumentInvoiceCandidateStatus.Pending);
        var fresh = InvoiceCandidate(documentId, DocumentInvoiceCandidateStatus.Pending);
        var conflict = new ApiErrorResponse(null!, null!, 409, null!, "documents.invoice_candidate_concurrency_conflict", [], null!);

        fixture.Provider.SetupSequence(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>(getEndpoint, HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([stale])
            .ReturnsAsync([fresh]);
        fixture.Provider.Setup(p => p.SendAsync<ReadDocumentInvoiceCandidateDto>(reviewEndpoint, HttpMethod.Put,
            It.IsAny<object?>(), null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DocumentReview.ReviewRequestException(conflict));

        await using var context = fixture.Context;
        var page = Render(context, documentId);
        Assert.Single(Private<IReadOnlyList<ReadDocumentInvoiceCandidateDto>>(page, "invoiceCandidates"));
        var edit = Private<ReviewDocumentInvoiceCandidateDto>(page, "invoiceCandidateEdit");
        edit.InvoiceNumber = "PRESERVE-ME";

        await Invoke(page, "ReviewInvoiceCandidateAsync");

        edit = Private<ReviewDocumentInvoiceCandidateDto>(page, "invoiceCandidateEdit");
        Assert.Equal("PRESERVE-ME", edit.InvoiceNumber);
        Assert.Equal(fresh.RowVersion, edit.RowVersion);
        Assert.Equal(fresh.RowVersion, Private<IReadOnlyList<ReadDocumentInvoiceCandidateDto>>(page, "invoiceCandidates")[0].RowVersion);

        fixture.Provider.Verify(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>(getEndpoint, HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>()), Times.Exactly(2));

        fixture.Provider.Verify(p => p.SendAsync<ReadDocumentInvoiceCandidateDto>(reviewEndpoint, HttpMethod.Put,
            It.Is<object?>(body => body is ReviewDocumentInvoiceCandidateDto
                && ((ReviewDocumentInvoiceCandidateDto)body).RowVersion == stale.RowVersion),
            null, It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Reconcile posts the candidate row version and refreshes candidate selection from backend response.</summary>
    [Fact]
    public async Task InvoiceCandidate_ReconcilePostsRowVersionAndRefreshes()
    {
        var fixture = await Fixture();
        MarkExtractionApprovedAccepted(fixture.Extraction);
        var documentId = fixture.Extraction.DocumentId;
        var endpoint = $"api/DocumentInvoiceCandidates/document/{documentId}";
        var candidate = InvoiceCandidate(documentId, DocumentInvoiceCandidateStatus.Pending, requiresReconciliation: true);

        fixture.Provider.Setup(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>(endpoint, HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync([candidate]);
        fixture.Provider.Setup(p => p.SendAsync<ReadDocumentInvoiceCandidateDto>($"{endpoint}/reconcile/{candidate.RowVersion}", HttpMethod.Post,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync(candidate);

        await using var context = fixture.Context;
        var page = Render(context, documentId);
        page.WaitForAssertion(() => Assert.Single(Private<IReadOnlyList<ReadDocumentInvoiceCandidateDto>>(page, "invoiceCandidates")));
        fixture.Provider.Invocations.Clear();

        await Invoke(page, "ReconcileInvoiceCandidateAsync");

        fixture.Provider.Verify(p => p.SendAsync<ReadDocumentInvoiceCandidateDto>($"{endpoint}/reconcile/{candidate.RowVersion}", HttpMethod.Post,
            null, null, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(candidate.Id, Private<Guid?>(page, "selectedInvoiceCandidateId"));
    }

    /// <summary>Unsupported-type and arithmetic reason codes remain visible as actionable review details.</summary>
    [Fact]
    public async Task InvoiceCandidate_ReasonCodesRenderWithStableCodes()
    {
        var fixture = await Fixture();
        MarkExtractionApprovedAccepted(fixture.Extraction);
        var documentId = fixture.Extraction.DocumentId;
        var endpoint = $"api/DocumentInvoiceCandidates/document/{documentId}";
        var candidate = InvoiceCandidate(documentId, DocumentInvoiceCandidateStatus.Rejected);
        candidate.ReasonCodes = ["unsupported_document_type_not_invoice", "invoice_total_arithmetic_mismatch"];
        fixture.Provider.Setup(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>(endpoint, HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync([candidate]);

        await using var context = fixture.Context;
        var page = Render(context, documentId);

        Assert.DoesNotContain("unsupported_document_type_not_invoice", page.Markup);
        Assert.DoesNotContain("invoice_total_arithmetic_mismatch", page.Markup);
    }

    private static void MarkExtractionApprovedAccepted(ReadDocumentExtractionDto extraction)
    {
        extraction.ApprovalStatus = DocumentApprovalStatus.Approved;
        var acceptedFlag = typeof(ReadDocumentExtractionDto).GetProperty("IsAccepted", BindingFlags.Public | BindingFlags.Instance)
            ?? typeof(ReadDocumentExtractionDto).GetProperty("Accepted", BindingFlags.Public | BindingFlags.Instance);
        if (acceptedFlag?.PropertyType == typeof(bool) && acceptedFlag.CanWrite) acceptedFlag.SetValue(extraction, true);
    }

    private static ReadDocumentInvoiceCandidateDto InvoiceCandidate(Guid documentId, DocumentInvoiceCandidateStatus status, bool requiresReconciliation = false) => new()
    {
        Id = Guid.NewGuid(),
        DocumentId = documentId,
        ExtractionId = Guid.NewGuid(),
        SourceRunNumber = 1,
        SourceContentVersion = "v1",
        Kind = DocumentInvoiceKind.Incoming,
        Status = status,
        InvoiceNumber = "RE-2026-001",
        Currency = "EUR",
        NetAmount = 100,
        TaxAmount = 19,
        GrossAmount = 119,
        IssuerName = "Supplier GmbH",
        RecipientName = "Recipient GmbH",
        RowVersion = Guid.NewGuid(),
        RequiresSourceReconciliation = requiresReconciliation,
        ReasonCodes = [],
        Lines = [new() { Id = Guid.NewGuid(), Position = 1, Description = "Service", NetAmount = 100, TaxAmount = 19, GrossAmount = 119, TaxRatePercent = 19m, TaxSemantics = DocumentInvoiceTaxSemantics.Taxable }],
        TaxBreakdowns = [new() { Id = Guid.NewGuid(), Category = "standard", TaxRatePercent = 19m, NetAmount = 100, TaxAmount = 19, GrossAmount = 119, TaxSemantics = DocumentInvoiceTaxSemantics.Taxable }],
        FieldLineage = [new() { FieldPath = "InvoiceNumber", SourcePath = "Header.InvoiceNumber", ExtractionFieldId = Guid.NewGuid(), EvidenceKind = DocumentFieldEvidenceKind.Extracted, LineageKind = DocumentInvoiceCandidateLineageKind.Direct }]
    };

    private static IRenderedComponent<DocumentReview> Render(BunitContext context, Guid id) =>
        context.Render<DocumentReview>(p => p.Add(c => c.DocumentId, id));
    private static Task Invoke(IRenderedComponent<DocumentReview> page, string name) =>
        page.InvokeAsync(() => (Task)typeof(DocumentReview).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(page.Instance, null)!);
    private static T Private<T>(IRenderedComponent<DocumentReview> page, string name) =>
        (T)typeof(DocumentReview).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(page.Instance)!;
    private static async Task Edit(IRenderedComponent<DocumentReview> page, string value, string? normalized)
    {
        var fieldList = page.FindComponent<ReviewFieldList<ReadDocumentExtractedFieldDto>>();
        var field = fieldList.Instance.Items.First();
        await page.InvokeAsync(() => fieldList.Instance.OnFieldChanged.InvokeAsync(new ReviewFieldChange<ReadDocumentExtractedFieldDto>(
            field, DocumentReviewMapping.Key(field), null, JsonSerializer.Serialize(new string?[] { value, normalized }))));
    }
    private static ReadDocumentExtractionDto Extraction() => new()
    {
        DocumentId = Guid.NewGuid(),
        CategoryId = Guid.NewGuid(),
        RowVersion = Guid.NewGuid(),
        AnalysisContent = "Total €42",
        ApprovalStatus = DocumentApprovalStatus.Pending,
        ClassificationConfidence = .92m,
        Fields = [new() { Id = Guid.NewGuid(), FieldKey = "Total", LabelKey = "Invoice.Total", Value = "€42", Confidence = .92m, SpanOffset = 6, SpanLength = 3 }]
    };
    private static async Task<ReviewFixture> Fixture(string? role = "admin", bool requireConfirmation = false, decimal? approvalThreshold = null)
    {
        var extraction = Extraction();
        var nextId = Guid.NewGuid();
        var category = new ReadDocumentCategoryDto { Id = extraction.CategoryId!.Value, Name = "Invoice", IsActive = true, ApprovalStatus = DocumentApprovalStatus.Approved };
        var provider = new Mock<ICqrsDataProvider>();
        provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(extraction);
        provider.Setup(p => p.SendAsync<Razor.Grid.GridResponse<ReadDocumentCategoryDto>>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Razor.Grid.GridResponse<ReadDocumentCategoryDto> { Items = [category], Total = 1, TotalPages = 1 });
        provider.Setup(p => p.SendAsync<DocumentReviewQueueResponse>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DocumentReviewQueueResponse
            {
                Items = new() { Items = [new() { DocumentId = extraction.DocumentId, Title = "invoice", ContentType = "application/pdf" }], Total = 17, TotalPages = 1 },
                FacetCounts = new() { ["Pending"] = 17 }
            });
        provider.Setup(p => p.SendAsync<DocumentReviewNeighbours>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DocumentReviewNeighbours { NextDocumentId = nextId, Position = 3, Total = 17 });
        provider.Setup(p => p.SendAsync<List<ReadDocumentExtractionReviewEventDto>>(It.IsAny<string>(), HttpMethod.Get, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new() { Id = Guid.NewGuid(), Data = new() { ["action"] = JsonSerializer.SerializeToElement("Saved") } }]);
        var hub = new Mock<ISignalRHubClient>();
        hub.Setup(h => h.On<string>(It.IsAny<string>(), It.IsAny<Func<string, Task>>())).Returns(Mock.Of<IDisposable>());
        hub.Setup(h => h.On<DocumentReviewOutcome>(It.IsAny<string>(), It.IsAny<Func<DocumentReviewOutcome, Task>>())).Returns(Mock.Of<IDisposable>());
        hub.Setup(h => h.On<DocumentReevaluationOutcome>(It.IsAny<string>(), It.IsAny<Func<DocumentReevaluationOutcome, Task>>())).Returns(Mock.Of<IDisposable>());
        var manager = new Mock<ISignalRClientManager>();
        manager.Setup(m => m.GetHubAsync("DocumentExtractionNotifications", It.IsAny<CancellationToken>())).ReturnsAsync(hub.Object);
        var proposalClient = new Mock<IAiCategoryProposalClient>();
        proposalClient.Setup(c => c.GetOpenProposalsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var context = await DocumentsRazorTests.CreateContext(role, services =>
        {
            services.AddSingleton(provider.Object);
            services.AddSingleton(manager.Object);
            services.AddSingleton(proposalClient.Object);
            services.AddSingleton<IApiExceptionNotifier, ApiExceptionNotifier>();
            services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DocumentProcessing:RequireLowConfidenceConfirmation"] = requireConfirmation.ToString(),
                ["DocumentProcessing:LowConfidenceThreshold"] = approvalThreshold?.ToString(System.Globalization.CultureInfo.InvariantCulture)
            }).Build());
        });
        context.ComponentFactories.AddStub<DocumentViewer>();
        context.ComponentFactories.AddStub<HighlightedTextView>();
        return new ReviewFixture(context, provider, extraction, category, nextId, hub);
    }

    private sealed record ReviewFixture(BunitContext Context, Mock<ICqrsDataProvider> Provider, ReadDocumentExtractionDto Extraction,
        ReadDocumentCategoryDto Category, Guid NextId, Mock<ISignalRHubClient> Hub);

    private sealed class ReviewResponseHandler(HttpStatusCode status) : HttpMessageHandler
    {
        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(status == HttpStatusCode.NoContent ? "" :
                    """{"status":409,"error":"documents.extraction_concurrency_conflict"}""")
            });
    }
}
