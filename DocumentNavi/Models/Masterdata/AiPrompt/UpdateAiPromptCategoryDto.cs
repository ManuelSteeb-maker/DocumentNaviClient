namespace DocumentNavi.Models.Masterdata.AiPrompt;

/// <summary>Represents the payload used to update an AI prompt category.</summary>
public sealed record UpdateAiPromptCategoryDto(
    string Key,
    string DisplayName,
    string? Description,
    int SortOrder,
    bool IsActive,
    string? Comment);