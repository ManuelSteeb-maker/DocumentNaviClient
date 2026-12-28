using Bunit;
using Bunit.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Razor.Components.Indicators;
using Razor.Components.JobUpdates;
using Razor.Cqrs;
using Razor.Services;
using DocumentNavi.Components.Pages.Crm;
using DocumentNavi.Components.Pages.Crm.DocumentAi;
using DocumentNavi.Models.Crm;
using DocumentNavi.Models.Crm.DocumentExtraction;

namespace RazorApp.Components.Tests.DocumentNavi.Components.Pages.Crm;

/// <summary>Tests on-demand row loading and live scan actions without reloading the document grid.</summary>
public sealed class DocumentRowDetailTests
{
    /// <summary>Parameter versions refresh only the mounted row detail and update its shared metadata.</summary>
    [Fact]
    public async Task RefreshVersion_ReloadsPipelineAndUpdatesRow()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        await using var context = await Context(provider);
        var changes = 0;
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document)
            .Add(c => c.OnRowChanged, () => changes++));
        Assert.Equal(DocumentProcessingStatus.Completed, document.ProcessingStatus);
        Assert.Equal(5, row.FindComponent<PipelineStepper>().Instance.Steps.Count);
        Assert.Equal(4, row.FindComponents<ConfidenceIndicator>().Count);
        Assert.DoesNotContain("OCR SECRET", row.Markup);
        Assert.Empty(row.FindComponents<DocumentExtractionSection>());
        row.Render(p => p.Add(c => c.RefreshVersion, 1));
        provider.Verify(p => p.SendAsync<List<ReadDocumentProcessingStepDto>>(
            $"api/Documents/{document.Id}/processing-steps", HttpMethod.Get, null, null, It.IsAny<CancellationToken>()), Times.Exactly(2));
        Assert.Equal(2, changes);
        row.Render(p => p.Add(c => c.RefreshVersion, 1));
        Assert.Equal(2, changes);
        provider.Verify(p => p.SendGridAsync<DocumentMetadata>(It.IsAny<string>(), It.IsAny<HttpMethod>(),
            It.IsAny<object>(), It.IsAny<IReadOnlyDictionary<string, string?>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>Rescan sends a pregenerated subscribed job ID, reconciles the response and refreshes on hub events.</summary>
    [Fact]
    public async Task Rescan_SubscribesBeforePostAndReconcilesJobResponse()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        var acceptedId = Guid.NewGuid();
        Guid requestedId = Guid.Empty;
        await using var context = await Context(provider);
        IRenderedComponent<DocumentRowDetail>? row = null;
        provider.Setup(p => p.SendAsync<ScanDocumentsResponse>("api/Documents/scan", HttpMethod.Post,
                It.IsAny<object>(), null, It.IsAny<CancellationToken>()))
            .Callback<string, HttpMethod, object, IReadOnlyDictionary<string, string?>?, CancellationToken>((_, _, body, _, _) =>
            {
                requestedId = (Guid)body.GetType().GetProperty("JobId")!.GetValue(body)!;
                Assert.Equal(requestedId, row!.FindComponent<Stub<JobUpdatePanel>>().Instance.Parameters.Get(c => c.JobKey));
            })
            .ReturnsAsync(new ScanDocumentsResponse { ScanJobId = acceptedId });
        row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document));
        var language = context.Services.GetRequiredService<LanguageService>();
        var rescan = row.FindComponents<MudBlazor.MudButton>().Single(b => b.Markup.Contains(language.T("Documents.Rescan")));
        await row.InvokeAsync(() => rescan.Instance.OnClick.InvokeAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
        Assert.NotEqual(Guid.Empty, requestedId);
        var panel = row.FindComponent<Stub<JobUpdatePanel>>();
        Assert.Equal(acceptedId, panel.Instance.Parameters.Get(c => c.JobKey));
        Assert.True(rescan.Instance.Disabled);
        var before = provider.Invocations.Count;
        var state = new JobUpdateState(language) { JobKey = acceptedId.ToString() };
        state.SetProgress(50, "service text not displayed");
        await row.InvokeAsync(() => panel.Instance.Parameters.Get(c => c.StateChanged).InvokeAsync(state));
        Assert.True(provider.Invocations.Count > before);
        Assert.DoesNotContain("service text not displayed", row.Markup);
    }

    /// <summary>Raw exceptions never become visible user feedback and scan failures reenable actions.</summary>
    [Fact]
    public async Task ScanFailure_ShowsOnlyLocalizedGenericError()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        provider.Setup(p => p.SendAsync<ScanDocumentsResponse>("api/Documents/scan", HttpMethod.Post,
            It.IsAny<object>(), null, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("RAW SECRET"));
        await using var context = await Context(provider);
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document));
        var rescan = row.FindComponents<MudBlazor.MudButton>().Single(b => b.Markup.Contains(context.Services.GetRequiredService<LanguageService>().T("Documents.Rescan")));
        await row.InvokeAsync(() => rescan.Instance.OnClick.InvokeAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
        Assert.DoesNotContain("RAW SECRET", row.Markup);
        Assert.Contains(context.Services.GetRequiredService<LanguageService>().T("Documents.Pipeline.ScanError"), row.Markup);
        Assert.False(rescan.Instance.Disabled);
    }

    /// <summary>A rejected rescan restores the attempt floor so later refreshes still display the persisted scan.</summary>
    [Fact]
    public async Task FailedRescan_LaterRefreshPreservesExistingAttempt()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        provider.Setup(p => p.SendAsync<ScanDocumentsResponse>("api/Documents/scan", HttpMethod.Post,
            It.IsAny<object>(), null, It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("scan rejected"));
        await using var context = await Context(provider);
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document));
        var rescan = row.FindComponents<MudBlazor.MudButton>().Single(b => b.Markup.Contains(
            context.Services.GetRequiredService<LanguageService>().T("Documents.Rescan")));
        await row.InvokeAsync(() => rescan.Instance.OnClick.InvokeAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
        row.Render(p => p.Add(c => c.RefreshVersion, 1));
        Assert.All(row.FindComponent<PipelineStepper>().Instance.Steps.Skip(1).Take(3),
            step => Assert.Equal(PipelineStepState.Succeeded, step.State));
        Assert.Equal(4, row.FindComponents<ConfidenceIndicator>().Count);
    }

    /// <summary>Terminal metadata for the newly requested attempt reenables rescan even if its hub terminal event was missed.</summary>
    [Theory]
    [InlineData(DocumentProcessingStatus.Completed)]
    [InlineData(DocumentProcessingStatus.Failed)]
    public async Task FastTerminalScan_WithoutTerminalEventReenablesRescan(DocumentProcessingStatus terminalStatus)
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        var requested = false;
        provider.Setup(p => p.SendAsync<ScanDocumentsResponse>("api/Documents/scan", HttpMethod.Post,
            It.IsAny<object>(), null, It.IsAny<CancellationToken>())).Callback(() => requested = true)
            .ReturnsAsync(new ScanDocumentsResponse());
        provider.Setup(p => p.SendAsync<DocumentMetadata>($"api/Documents/{document.Id}", HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync(() => new DocumentMetadata
            { Id = document.Id, ProcessingStatus = requested ? terminalStatus : DocumentProcessingStatus.Completed });
        provider.Setup(p => p.SendAsync<List<ReadDocumentProcessingStepDto>>($"api/Documents/{document.Id}/processing-steps",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(() =>
                requested && terminalStatus == DocumentProcessingStatus.Failed
                    ? [new() { Step = DocumentPipelineStep.Ocr, State = DocumentProcessingStepState.Failed, Attempt = 2 }]
                    : Enum.GetValues<DocumentPipelineStep>().Select(stage => new ReadDocumentProcessingStepDto
                    { Step = stage, State = DocumentProcessingStepState.Succeeded, Attempt = requested ? 2 : 1 }).ToList());
        await using var context = await Context(provider);
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document));
        var rescan = row.FindComponents<MudBlazor.MudButton>().Single(b => b.Markup.Contains(
            context.Services.GetRequiredService<LanguageService>().T("Documents.Rescan")));
        await row.InvokeAsync(() => rescan.Instance.OnClick.InvokeAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
        Assert.True(requested);
        Assert.Equal(terminalStatus, document.ProcessingStatus);
        Assert.False(rescan.Instance.Disabled);
    }

    /// <summary>An obsolete submission must not clear a newer document's rescan busy state.</summary>
    [Fact]
    public async Task ObsoleteRescanCompletion_DoesNotClearNewSubmissionBusyState()
    {
        var firstDocument = new DocumentMetadata { Id = Guid.NewGuid() };
        var secondDocument = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(firstDocument);
        var firstResponse = new TaskCompletionSource<ScanDocumentsResponse?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondResponse = new TaskCompletionSource<ScanDocumentsResponse?>(TaskCreationOptions.RunContinuationsAsynchronously);
        provider.SetupSequence(p => p.SendAsync<ScanDocumentsResponse>("api/Documents/scan", HttpMethod.Post,
            It.IsAny<object>(), null, It.IsAny<CancellationToken>())).Returns(firstResponse.Task).Returns(secondResponse.Task);
        await using var context = await Context(provider);
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, firstDocument));
        var method = typeof(DocumentRowDetail).GetMethod("RescanAsync",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var firstSubmission = row.InvokeAsync(() => (Task)method.Invoke(row.Instance, null)!);
        row.WaitForAssertion(() => provider.Verify(p => p.SendAsync<ScanDocumentsResponse>("api/Documents/scan", HttpMethod.Post,
            It.IsAny<object>(), null, It.IsAny<CancellationToken>()), Times.Once));
        row.Render(p => p.Add(c => c.Document, secondDocument));
        var secondSubmission = row.InvokeAsync(() => (Task)method.Invoke(row.Instance, null)!);
        row.WaitForAssertion(() => provider.Verify(p => p.SendAsync<ScanDocumentsResponse>("api/Documents/scan", HttpMethod.Post,
            It.IsAny<object>(), null, It.IsAny<CancellationToken>()), Times.Exactly(2)));
        firstResponse.SetResult(new());
        await firstSubmission;
        Assert.True((bool)typeof(DocumentRowDetail).GetField("scanStarting",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(row.Instance)!);
        secondResponse.SetResult(new());
        await secondSubmission;
    }

    /// <summary>The download action forwards the persisted document to the page's authenticated download flow.</summary>
    [Fact]
    public async Task Download_UsesPageCallback()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        await using var context = await Context(provider);
        DocumentMetadata? downloaded = null;
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document)
            .Add(c => c.OnDownload, item => downloaded = item));
        var button = row.FindComponents<MudBlazor.MudButton>().Single(b =>
            b.Markup.Contains(context.Services.GetRequiredService<LanguageService>().T("Documents.Download")));
        await row.InvokeAsync(() => button.Instance.OnClick.InvokeAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
        Assert.Same(document, downloaded);
    }

    /// <summary>Success between stages remains visible while unstarted stages and old extraction values stay pending.</summary>
    [Fact]
    public async Task PartialAttempt_ShowsCompletedOcrWithoutOldKeyFields()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        provider.Setup(p => p.SendAsync<DocumentMetadata>($"api/Documents/{document.Id}", HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync(new DocumentMetadata
            { Id = document.Id, ProcessingStatus = DocumentProcessingStatus.Processing });
        provider.Setup(p => p.SendAsync<List<ReadDocumentProcessingStepDto>>($"api/Documents/{document.Id}/processing-steps",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(
                [new() { Step = DocumentPipelineStep.Ocr, State = DocumentProcessingStepState.Succeeded, Attempt = 2 }]);
        await using var context = await Context(provider);
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document));
        var steps = row.FindComponent<PipelineStepper>().Instance.Steps;
        Assert.Equal(PipelineStepState.Succeeded, steps[1].State);
        Assert.All(steps.Skip(2), s => Assert.Equal(PipelineStepState.Pending, s.State));
        Assert.Empty(row.FindComponents<ConfidenceIndicator>());
    }

    /// <summary>Missing extraction does not hide persisted failed stages or prevent metadata refresh.</summary>
    [Fact]
    public async Task Extraction404_PreservesFailedStageAndSafeError()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        provider.Setup(p => p.SendAsync<DocumentMetadata>($"api/Documents/{document.Id}", HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync(new DocumentMetadata
            { Id = document.Id, ProcessingStatus = DocumentProcessingStatus.Failed, LastFailedStep = DocumentPipelineStep.Classification });
        provider.Setup(p => p.SendAsync<List<ReadDocumentProcessingStepDto>>($"api/Documents/{document.Id}/processing-steps",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(
                [new() { Step = DocumentPipelineStep.Classification, State = DocumentProcessingStepState.Failed, Attempt = 2, ErrorMessage = "RAW BACKEND ERROR" }]);
        provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>($"api/Documents/{document.Id}/extraction?includeSteps=true",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ThrowsAsync(
                new HttpRequestException("RAW 404 DETAILS", null, System.Net.HttpStatusCode.NotFound));
        await using var context = await Context(provider);
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document));
        var steps = row.FindComponent<PipelineStepper>().Instance.Steps;
        Assert.Equal(PipelineStepState.Failed, steps[2].State);
        Assert.Equal(DocumentProcessingStatus.Failed, document.ProcessingStatus);
        Assert.Equal(DocumentPipelineStep.Classification, document.LastFailedStep);
        Assert.DoesNotContain("RAW", row.Markup);
        Assert.Equal(context.Services.GetRequiredService<LanguageService>().T("Documents.Pipeline.StepFailed"), steps[2].ErrorText);
    }

    /// <summary>The row opens the dedicated review route and keeps the read-only quick view available.</summary>
    [Fact]
    public async Task ReviewEntry_OpensWorkspaceAndRetainsQuickView()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        provider.Setup(p => p.SendAsync<DocumentMetadata>($"api/Documents/{document.Id}", HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync(() => new DocumentMetadata
            {
                Id = document.Id,
                ProcessingStatus = DocumentProcessingStatus.Completed
            });
        provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>(It.Is<string>(url => url.StartsWith($"api/Documents/{document.Id}/extraction")),
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(() => new ReadDocumentExtractionDto
            { DocumentId = document.Id, ApprovalStatus = DocumentApprovalStatus.Pending });
        await using var context = await Context(provider);
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document));
        var openReview = row.FindComponents<MudBlazor.MudButton>().Single(b =>
            b.Markup.Contains(context.Services.GetRequiredService<LanguageService>().T("Documents.OpenReview")));
        Assert.Equal($"/crm/documents/review/{document.Id}?facet=pending", openReview.Instance.Href);
        var quickView = row.FindComponents<MudBlazor.MudButton>().Single(b =>
            b.Markup.Contains(context.Services.GetRequiredService<LanguageService>().T("Documents.Extraction.QuickView")));
        await row.InvokeAsync(() => quickView.Instance.OnClick.InvokeAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));
        _ = row.FindComponent<DocumentExtractionSection>();
        provider.Verify(p => p.SendAsync<ReadDocumentExtractionDto>(It.IsAny<string>(), HttpMethod.Post,
            It.IsAny<object?>(), null, It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>Review link preserves source documents context through encoded return URL when provided.</summary>
    [Fact]
    public async Task ReviewEntry_IncludesEncodedReturnUrl_WhenProvided()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        await using var context = await Context(provider);

        var row = context.Render<DocumentRowDetail>(p => p
            .Add(c => c.Document, document)
            .Add(c => c.ReviewReturnUrl, "/crm/documents?view=extractions&categoryKey=abc"));

        var openReview = row.FindComponents<MudBlazor.MudButton>().Single(b =>
            b.Markup.Contains(context.Services.GetRequiredService<LanguageService>().T("Documents.OpenReview")));

        Assert.Equal($"/crm/documents/review/{document.Id}?facet=pending&returnUrl=%2Fcrm%2Fdocuments%3Fview%3Dextractions%26categoryKey%3Dabc", openReview.Instance.Href);
    }

    /// <summary>Optional workflow link is shown only when row has accepted extraction and proposal data.</summary>
    [Fact]
    public async Task OptionalWorkflowLink_ShowsWhenProposalEligible()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);

        provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>($"api/Documents/{document.Id}/extraction?target=Accepted",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(new ReadDocumentExtractionDto
            { DocumentId = document.Id, IsAccepted = true, ApprovalStatus = DocumentApprovalStatus.Approved, Provider = "p", ModelId = "m" });
        provider.Setup(p => p.SendAsync<ReadDocumentPartyMatchesResultDto>($"api/DocumentParties/document/{document.Id}",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(new ReadDocumentPartyMatchesResultDto
            { DocumentId = document.Id, RowVersion = "row-v-eligible", Matches = [new ReadDocumentPartyMatchDto { CandidateId = Guid.NewGuid(), Status = DocumentPartyMatchStatus.Proposed, Role = DocumentPartyRole.Supplier, ContactId = Guid.NewGuid(), ContactDisplayName = "A", ExplanationCode = "x" }] });

        await using var context = await Context(provider);
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document));

        Assert.Contains($"/crm/documents/optional-workflow/{document.Id}", row.Markup);
        Assert.Contains($"/crm/documents/cases-relationships/{document.Id}", row.Markup);
    }

    /// <summary>Optional workflow link remains hidden when proposal criteria are not met.</summary>
    [Fact]
    public async Task OptionalWorkflowLink_HiddenWhenNoProposal()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);

        provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>($"api/Documents/{document.Id}/extraction?target=Accepted",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(new ReadDocumentExtractionDto
            { DocumentId = document.Id, IsAccepted = true, ApprovalStatus = DocumentApprovalStatus.Approved, Provider = "p", ModelId = "m" });
        provider.Setup(p => p.SendAsync<ReadDocumentPartyMatchesResultDto>($"api/DocumentParties/document/{document.Id}",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(new ReadDocumentPartyMatchesResultDto
            { DocumentId = document.Id, RowVersion = "row-v-hidden", Matches = [] });
        provider.Setup(p => p.SendAsync<List<ReadDocumentInvoiceCandidateDto>>($"api/DocumentInvoiceCandidates/document/{document.Id}",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await using var context = await Context(provider);
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document));

        Assert.DoesNotContain($"/crm/documents/optional-workflow/{document.Id}", row.Markup);
        Assert.DoesNotContain($"/crm/documents/cases-relationships/{document.Id}", row.Markup);
    }

    /// <summary>Language notifications rebuild cached step text without HTTP reloads and detach on disposal.</summary>
    [Fact]
    public async Task LanguageChange_RebuildsCachedTextWithoutReloadAndDisposesSubscription()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        await using var context = await Context(provider);
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document));
        var language = context.Services.GetRequiredService<LanguageService>();
        var notification = typeof(LanguageService).GetField("OnChange",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var listeners = (Action)notification.GetValue(language)!;
        Assert.Contains(listeners.GetInvocationList(), listener => ReferenceEquals(listener.Target, row.Instance));
        var previousSteps = row.FindComponent<PipelineStepper>().Instance.Steps;
        var calls = provider.Invocations.Count;
        await row.InvokeAsync(() => listeners.Invoke());
        Assert.NotSame(previousSteps, row.FindComponent<PipelineStepper>().Instance.Steps);
        Assert.Equal(calls, provider.Invocations.Count);
        var instance = row.Instance;
        if (instance is IAsyncDisposable asyncDisposable)
            await row.InvokeAsync(() => asyncDisposable.DisposeAsync().AsTask());
        else
            await row.InvokeAsync(instance.Dispose);
        var remaining = (Action?)notification.GetValue(language);
        Assert.DoesNotContain(remaining?.GetInvocationList() ?? [], listener => ReferenceEquals(listener.Target, instance));
    }

    /// <summary>Late scan events older than the last applied update do not trigger additional reloads.</summary>
    [Fact]
    public async Task OnScanStateChanged_IgnoresOutOfOrderEvents()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        var acceptedId = Guid.NewGuid();
        provider.Setup(p => p.SendAsync<ScanDocumentsResponse>("api/Documents/scan", HttpMethod.Post,
            It.IsAny<object>(), null, It.IsAny<CancellationToken>())).ReturnsAsync(new ScanDocumentsResponse { ScanJobId = acceptedId });

        await using var context = await Context(provider);
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document));
        var language = context.Services.GetRequiredService<LanguageService>();
        var rescan = row.FindComponents<MudBlazor.MudButton>().Single(b => b.Markup.Contains(language.T("Documents.Rescan")));
        await row.InvokeAsync(() => rescan.Instance.OnClick.InvokeAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs()));

        var panel = row.FindComponent<Stub<JobUpdatePanel>>();
        var callsAfterRescan = provider.Invocations.Count;

        var newer = new JobUpdateState(language) { JobKey = acceptedId.ToString(), LastUpdatedUtc = DateTime.UtcNow };
        newer.SetProgress(40, "NEWER");
        await row.InvokeAsync(() => panel.Instance.Parameters.Get(c => c.StateChanged).InvokeAsync(newer));

        var callsAfterNewer = provider.Invocations.Count;

        var older = new JobUpdateState(language) { JobKey = acceptedId.ToString(), LastUpdatedUtc = DateTime.UtcNow.AddMinutes(-2) };
        older.SetProgress(20, "OLDER");
        await row.InvokeAsync(() => panel.Instance.Parameters.Get(c => c.StateChanged).InvokeAsync(older));

        Assert.True(callsAfterNewer > callsAfterRescan);
        Assert.Equal(callsAfterNewer, provider.Invocations.Count);
        Assert.DoesNotContain("OLDER", row.Markup);
    }

    /// <summary>Row detail shows explicit unavailable messaging for unsupported cancel capability.</summary>
    [Fact]
    public async Task RowDetail_ShowsCancelUnavailableCapabilityMessage()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        await using var context = await Context(provider);
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document));

        var cancelButton = row.FindComponents<MudBlazor.MudButton>().Single(b => b.Markup.Contains("Documents.Batch.Cancel"));
        Assert.True(cancelButton.Instance.Disabled);
        Assert.Contains(context.Services.GetRequiredService<LanguageService>().T("Documents.Workspace.CapabilityUnavailable"), row.Markup);
    }

    /// <summary>Backend snapshot blockers, including missing fields, are shown without extracting values.</summary>
    [Fact]
    public async Task PendingReview_ShowsHistoricalAutoApprovalBlockers()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        var detail = System.Text.Json.JsonSerializer.Deserialize<ReadDocumentExtractionDto>(
            """{"approvalStatus":0,"autoApprovalSnapshot":{"version":1,"policyVersion":"v1","isEligible":false,"classificationThreshold":0.85,"fieldConfidenceThreshold":0.8,"blockers":[{"reasonCode":"documents.extraction_required_fields_missing","hintCode":"DocumentField.Required","fieldKey":"InvoiceDate","relatedEntityId":null},{"reasonCode":"documents.extraction_category_not_approved"}]}}""",
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;
        detail.ApprovalStatus = DocumentApprovalStatus.Pending;
        provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>($"api/Documents/{document.Id}/extraction?includeSteps=true",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(detail);
        await using var context = await Context(provider);
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document));
        var language = context.Services.GetRequiredService<LanguageService>();

        Assert.Contains(language.T("Documents.Pipeline.AutoApprovalBlockersHistorical"), row.Markup);
        Assert.Contains(language.T("documents.extraction_required_fields_missing"), row.Markup);
        Assert.Contains(language.T("documents.extraction_category_not_approved"), row.Markup);
        Assert.Contains(language.T("DocumentField.Required"), row.Markup);
        Assert.Contains("InvoiceDate", row.Markup);
        Assert.Equal(0.85m, detail.AutoApprovalSnapshot!.ClassificationThreshold);
        Assert.Null(detail.AutoApprovalSnapshot.Blockers[0].RelatedEntityId);
    }

    /// <summary>Absent and eligible historical snapshots are not mistaken for blocking reasons.</summary>
    [Theory]
    [InlineData(false, "Documents.Pipeline.AutoApprovalSnapshotUnavailable")]
    [InlineData(true, "Documents.Pipeline.AutoApprovalSnapshotEligible")]
    public async Task PendingReview_ExplainsSnapshotsWithoutBlockers(bool eligible, string expectedKey)
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        var detail = new ReadDocumentExtractionDto
        {
            ApprovalStatus = DocumentApprovalStatus.Pending,
            AutoApprovalSnapshot = eligible ? new DocumentAutoApprovalSnapshot { IsEligible = true } : null
        };
        provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>($"api/Documents/{document.Id}/extraction?includeSteps=true",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(detail);
        await using var context = await Context(provider);
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document));
        var language = context.Services.GetRequiredService<LanguageService>();

        Assert.Contains(language.T(expectedKey), row.Markup);
        Assert.DoesNotContain(language.T("Documents.Pipeline.AutoApprovalBlockersHistorical"), row.Markup);
    }

    /// <summary>Refreshing the current run replaces old reasons and final approval hides the pending-review explanation.</summary>
    [Fact]
    public async Task ReviewReasons_RefreshWithRunAndHideAfterApproval()
    {
        var document = new DocumentMetadata { Id = Guid.NewGuid() };
        var provider = Provider(document);
        var detail = new ReadDocumentExtractionDto
        {
            ApprovalStatus = DocumentApprovalStatus.Pending,
            AutoApprovalSnapshot = new DocumentAutoApprovalSnapshot
            {
                Blockers = [new DocumentAutoApprovalBlocker { ReasonCode = "documents.first_reason" }]
            }
        };
        provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>($"api/Documents/{document.Id}/extraction?includeSteps=true",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(() => detail);
        await using var context = await Context(provider);
        var row = context.Render<DocumentRowDetail>(p => p.Add(c => c.Document, document));
        var language = context.Services.GetRequiredService<LanguageService>();
        Assert.Contains(language.T("documents.first_reason"), row.Markup);

        detail = new ReadDocumentExtractionDto
        {
            ApprovalStatus = DocumentApprovalStatus.Pending,
            AutoApprovalSnapshot = new DocumentAutoApprovalSnapshot
            {
                Blockers = [new DocumentAutoApprovalBlocker { ReasonCode = "documents.second_reason" }]
            }
        };
        row.Render(p => p.Add(c => c.RefreshVersion, 1));
        Assert.DoesNotContain(language.T("documents.first_reason"), row.Markup);
        Assert.Contains(language.T("documents.second_reason"), row.Markup);

        detail.ApprovalStatus = DocumentApprovalStatus.Approved;
        row.Render(p => p.Add(c => c.RefreshVersion, 2));
        Assert.DoesNotContain(language.T("documents.second_reason"), row.Markup);
        Assert.DoesNotContain(language.T("Documents.Pipeline.AutoApprovalBlockersHistorical"), row.Markup);
    }

    private static async Task<BunitContext> Context(Mock<ICqrsDataProvider> provider)
    {
        var context = await DocumentsRazorTests.CreateContext("admin", services => services.AddSingleton(provider.Object));
        context.ComponentFactories.AddStub<JobUpdatePanel>();
        return context;
    }

    private static Mock<ICqrsDataProvider> Provider(DocumentMetadata document)
    {
        var provider = new Mock<ICqrsDataProvider>();
        provider.Setup(p => p.SendAsync<DocumentMetadata>($"api/Documents/{document.Id}", HttpMethod.Get,
            null, null, It.IsAny<CancellationToken>())).ReturnsAsync(new DocumentMetadata
            { Id = document.Id, ProcessingStatus = DocumentProcessingStatus.Completed });
        provider.Setup(p => p.SendAsync<List<ReadDocumentProcessingStepDto>>($"api/Documents/{document.Id}/processing-steps",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(
                Enum.GetValues<DocumentPipelineStep>().Select(s => new ReadDocumentProcessingStepDto
                { Step = s, State = DocumentProcessingStepState.Succeeded, Attempt = 1 }).ToList());
        provider.Setup(p => p.SendAsync<ReadDocumentExtractionDto>($"api/Documents/{document.Id}/extraction?includeSteps=true",
            HttpMethod.Get, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(new ReadDocumentExtractionDto
            {
                DocumentId = document.Id,
                ExtractedText = "OCR SECRET",
                Fields = Enumerable.Range(0, 6).Select(i => new ReadDocumentExtractedFieldDto
                { FieldKey = $"field{i}", Value = $"value{i}", Confidence = 0.9m }).ToList()
            });
        return provider;
    }
}
