namespace DocumentNavi.Models.Masterdata.AiPrompt;

/// <summary>Represents the payload used to update an AI prompt.</summary>
public sealed record UpdateAiPromptDto(
    string Key,
    string Prompt,
    Guid AiPromptCategoryId,
    string? Comment);