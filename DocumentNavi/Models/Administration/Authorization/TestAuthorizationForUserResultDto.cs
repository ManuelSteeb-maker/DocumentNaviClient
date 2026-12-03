namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Result payload for admin-driven authorization checks against a target user.
/// </summary>
public sealed class TestAuthorizationForUserResultDto
{
    /// <summary>
    /// Indicates whether the authorization check succeeded.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Human-readable status message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Detailed authorization output.
    /// </summary>
    public TestAuthorizationForUserDetailsDto? Details { get; set; }
}
