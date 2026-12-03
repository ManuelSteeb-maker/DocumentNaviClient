namespace DocumentNavi.Models.Masterdata.AiPrompt;

/// <summary>Represents the payload used to create an AI prompt category.</summary>
public sealed record CreateAiPromptCategoryDto(
    string Key,
    string DisplayName,
    string? Description,
    int SortOrder,
    bool IsActive,
    string? Comment);