using DocumentNavi.Services.Crm;
using DocumentNavi.Models.Crm;

namespace RazorApp.UnitTests.DocumentNavi.Services.Crm;

/// <summary>Tests the mapping of AI category proposal decisions to resolve requests and their validation.</summary>
public sealed class AiCategoryProposalRequestMapperTests
{
    /// <summary>Verifies accept copies the edited settings and keeps the proposal identifier.</summary>
    [Fact]
    public void Map_Accept_CopiesEditedSettings()
    {
        var proposal = CreateProposal();
        var model = CreateValidEditModel();

        var request = AiCategoryProposalRequestMapper.Map(proposal, AiCategoryProposalDecision.Accept, model, null, reanalyzeAffectedDocuments: true);

        Assert.Equal(proposal.Id, request.CategoryId);
        Assert.Equal(AiCategoryProposalDecision.Accept, request.Decision);
        Assert.True(request.ReanalyzeAffectedDocuments);
        Assert.NotNull(request.Accept);
        Assert.Equal(model.Name, request.Accept!.Name);
        Assert.Equal(model.DocumentType, request.Accept.DocumentType);
        Assert.Equal(model.Direction, request.Accept.Direction);
        Assert.Equal(model.Keywords, request.Accept.Keywords);
        Assert.Equal(model.AutoApproveConfidence, request.Accept.AutoApproveConfidence);
        Assert.Equal(model.AutomationMode, request.Accept.AutomationMode);
        Assert.Equal(model.AutoPromoteFromLearning, request.Accept.AutoPromoteFromLearning);
        Assert.Null(request.MergeIntoCategoryId);
    }

    /// <summary>Verifies merge sends the selected target and no accept payload.</summary>
    [Fact]
    public void Map_Merge_SendsTargetCategory()
    {
        var proposal = CreateProposal();
        var target = Guid.NewGuid();

        var request = AiCategoryProposalRequestMapper.Map(proposal, AiCategoryProposalDecision.Merge, CreateValidEditModel(), target, reanalyzeAffectedDocuments: false);

        Assert.Equal(AiCategoryProposalDecision.Merge, request.Decision);
        Assert.Equal(target, request.MergeIntoCategoryId);
        Assert.Null(request.Accept);
        Assert.False(request.ReanalyzeAffectedDocuments);
    }

    /// <summary>Verifies discard sends neither accept settings nor a merge target.</summary>
    [Fact]
    public void Map_Discard_SendsOnlyDecision()
    {
        var proposal = CreateProposal();

        var request = AiCategoryProposalRequestMapper.Map(proposal, AiCategoryProposalDecision.Discard, CreateValidEditModel(), Guid.NewGuid(), reanalyzeAffectedDocuments: false);

        Assert.Equal(AiCategoryProposalDecision.Discard, request.Decision);
        Assert.Null(request.Accept);
        Assert.Null(request.MergeIntoCategoryId);
    }

    /// <summary>Verifies a valid accept passes validation.</summary>
    [Fact]
    public void Validate_Accept_ValidModel_HasNoErrors()
    {
        var errors = AiCategoryProposalRequestMapper.Validate(CreateProposal(), AiCategoryProposalDecision.Accept, CreateValidEditModel(), null);

        Assert.Empty(errors);
    }

    /// <summary>Verifies accept reuses the category annotations, so a missing name is reported.</summary>
    [Fact]
    public void Validate_Accept_MissingName_ReportsError()
    {
        var model = CreateValidEditModel();
        model.Name = " ";

        var errors = AiCategoryProposalRequestMapper.Validate(CreateProposal(), AiCategoryProposalDecision.Accept, model, null);

        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(DocumentCategoryEditModel.Name)));
    }

    /// <summary>Verifies the auto-approve threshold outside 0 to 1 is reported on accept.</summary>
    [Fact]
    public void Validate_Accept_ThresholdOutOfRange_ReportsError()
    {
        var model = CreateValidEditModel();
        model.AutoApproveConfidence = 1.5m;

        var errors = AiCategoryProposalRequestMapper.Validate(CreateProposal(), AiCategoryProposalDecision.Accept, model, null);

        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(DocumentCategoryEditModel.AutoApproveConfidence)));
    }

    /// <summary>Verifies merge requires a target category.</summary>
    [Fact]
    public void Validate_Merge_WithoutTarget_ReportsError()
    {
        var errors = AiCategoryProposalRequestMapper.Validate(CreateProposal(), AiCategoryProposalDecision.Merge, CreateValidEditModel(), null);

        Assert.Single(errors);
    }

    /// <summary>Verifies a proposal cannot be merged into itself.</summary>
    [Fact]
    public void Validate_Merge_IntoItself_ReportsError()
    {
        var proposal = CreateProposal();

        var errors = AiCategoryProposalRequestMapper.Validate(proposal, AiCategoryProposalDecision.Merge, CreateValidEditModel(), proposal.Id);

        Assert.Single(errors);
    }

    /// <summary>Verifies discard needs no validation.</summary>
    [Fact]
    public void Validate_Discard_HasNoErrors()
    {
        var model = CreateValidEditModel();
        model.Name = string.Empty;

        var errors = AiCategoryProposalRequestMapper.Validate(CreateProposal(), AiCategoryProposalDecision.Discard, model, null);

        Assert.Empty(errors);
    }

    private static AiCategoryProposalDto CreateProposal() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Parking ticket",
        Key = "PARKING_TICKET",
        AffectedDocumentCount = 2,
        AverageConfidence = 0.71m
    };

    private static DocumentCategoryEditModel CreateValidEditModel() => new()
    {
        Key = "PARKING_TICKET",
        Name = "Parking ticket",
        DocumentType = DocumentType.Other,
        Direction = DocumentDirection.Incoming,
        Keywords = "Verwarnungsgeld, Parkverstoß",
        AutoApproveConfidence = 0.85m,
        AutomationMode = DocumentCategoryAutomationMode.On,
        AutoPromoteFromLearning = true
    };
}
