namespace DocumentNavi.Models.Administration.Authorization;

/// <summary>
/// Effective permission projection resolved for a selected user.
/// </summary>
public sealed class EffectiveKeycloakPermissionDto
{
    /// <summary>
    /// Permission name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Indicates whether the permission is effectively granted to the user.
    /// </summary>
    public bool IsEffective { get; set; }

    /// <summary>
    /// Roles associated with this permission.
    /// </summary>
    public IReadOnlyList<string> Roles { get; set; } = [];

    /// <summary>
    /// Optional diagnostic sources used to evaluate the permission.
    /// </summary>
    public IReadOnlyList<string> Sources { get; set; } = [];
}
