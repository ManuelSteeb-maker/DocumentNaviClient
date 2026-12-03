using System.ComponentModel.DataAnnotations;
using DocumentNavi.Models.Crm;

namespace DocumentNavi.Services.Crm;

/// <summary>Maps an admin decision on an AI category proposal to a resolve request and validates it.</summary>
public static class AiCategoryProposalRequestMapper
{
    /// <summary>Builds the resolve request for the selected decision.</summary>
    /// <param name="proposal">The proposal being resolved.</param>
    /// <param name="decision">The selected option.</param>
    /// <param name="acceptModel">Editable category settings, used for <see cref="AiCategoryProposalDecision.Accept"/>.</param>
    /// <param name="mergeIntoCategoryId">Target category, used for <see cref="AiCategoryProposalDecision.Merge"/>.</param>
    /// <param name="reanalyzeAffectedDocuments">Whether affected documents are re-analyzed with the selected model.</param>
    /// <returns>The resolve request to send to the backend.</returns>
    public static ResolveAiCategoryProposalDto Map(
        AiCategoryProposalDto proposal,
        AiCategoryProposalDecision decision,
        DocumentCategoryEditModel acceptModel,
        Guid? mergeIntoCategoryId,
        bool reanalyzeAffectedDocuments)
    {
        var request = new ResolveAiCategoryProposalDto
        {
            CategoryId = proposal.Id,
            Decision = decision,
            ReanalyzeAffectedDocuments = reanalyzeAffectedDocuments
        };

        switch (decision)
        {
            case AiCategoryProposalDecision.Accept:
                request.Accept = new AcceptAiCategoryProposalDto
                {
                    Name = acceptModel.Name,
                    DocumentType = acceptModel.DocumentType,
                    Direction = acceptModel.Direction,
                    Keywords = acceptModel.Keywords,
                    PrebuiltDocumentModelId = acceptModel.PrebuiltDocumentModelId,
                    AutoApproveConfidence = acceptModel.AutoApproveConfidence,
                    AutomationMode = acceptModel.AutomationMode,
                    AutoPromoteFromLearning = acceptModel.AutoPromoteFromLearning
                };
                break;
            case AiCategoryProposalDecision.Merge:
                request.MergeIntoCategoryId = mergeIntoCategoryId;
                break;
            case AiCategoryProposalDecision.Discard:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(decision), decision, null);
        }

        return request;
    }

    /// <summary>Validates the inputs of the selected decision.</summary>
    /// <param name="proposal">The proposal being resolved.</param>
    /// <param name="decision">The selected option.</param>
    /// <param name="acceptModel">Editable category settings, validated for <see cref="AiCategoryProposalDecision.Accept"/>.</param>
    /// <param name="mergeIntoCategoryId">Target category, required for <see cref="AiCategoryProposalDecision.Merge"/>.</param>
    /// <returns>The validation errors; empty when the decision can be submitted.</returns>
    public static IReadOnlyList<ValidationResult> Validate(
        AiCategoryProposalDto proposal,
        AiCategoryProposalDecision decision,
        DocumentCategoryEditModel acceptModel,
        Guid? mergeIntoCategoryId)
    {
        var results = new List<ValidationResult>();

        switch (decision)
        {
            case AiCategoryProposalDecision.Accept:
                Validator.TryValidateObject(acceptModel, new ValidationContext(acceptModel), results, validateAllProperties: true);
                break;
            case AiCategoryProposalDecision.Merge:
                if (mergeIntoCategoryId is null || mergeIntoCategoryId == Guid.Empty)
                {
                    results.Add(new ValidationResult("A target category is required to merge.", [nameof(mergeIntoCategoryId)]));
                }
                else if (mergeIntoCategoryId == proposal.Id)
                {
                    results.Add(new ValidationResult("A proposal cannot be merged into itself.", [nameof(mergeIntoCategoryId)]));
                }
                break;
        }

        return results;
    }
}
