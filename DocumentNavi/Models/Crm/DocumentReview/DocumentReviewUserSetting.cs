namespace DocumentNavi.Models.Crm;

/// <summary>Existing user-setting wire model; the framework's equivalent model is internal.</summary>
public sealed class DocumentReviewUserSetting
{
    /// <summary>Persisted setting identity.</summary>
    public Guid Id { get; set; }
    /// <summary>Authenticated user's identity.</summary>
    public Guid AppUserId { get; set; }
    /// <summary>Stable setting key.</summary>
    public string SettingName { get; set; } = "";
    /// <summary>Serialized setting value.</summary>
    public string SettingValue { get; set; } = "";
}
