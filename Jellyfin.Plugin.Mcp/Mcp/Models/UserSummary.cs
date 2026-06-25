namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A summary of a Jellyfin user account.
/// </summary>
/// <param name="Id">The user id (GUID, "N" format).</param>
/// <param name="Name">The user name.</param>
/// <param name="IsAdministrator">Whether the user is an administrator.</param>
/// <param name="LastLoginDate">The last login timestamp (ISO 8601), if any.</param>
/// <param name="LastActivityDate">The last activity timestamp (ISO 8601), if any.</param>
public sealed record UserSummary(
    string Id,
    string Name,
    bool IsAdministrator,
    string? LastLoginDate,
    string? LastActivityDate);
