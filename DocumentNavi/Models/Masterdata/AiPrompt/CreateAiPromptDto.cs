namespace DocumentNavi.Models.Masterdata.AiPrompt;

/// <summary>Represents the payload used to create an AI prompt.</summary>
public sealed record CreateAiPromptDto(
    string Key,
    string Prompt,
    Guid AiPromptCategoryId,
    string? Comment);