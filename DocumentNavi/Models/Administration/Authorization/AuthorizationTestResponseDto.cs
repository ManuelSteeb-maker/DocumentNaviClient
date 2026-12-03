namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Response payload returned by test authorization endpoints.
/// </summary>
public sealed class AuthorizationTestResponseDto
{
    /// <summary>
    /// Indicates whether the authorization test succeeded.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Optional response message.
    /// </summary>
    public string? Message { get; set; }
}
