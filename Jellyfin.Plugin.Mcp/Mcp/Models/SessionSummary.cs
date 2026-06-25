namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A summary of an active session.
/// </summary>
/// <param name="Id">The session id.</param>
/// <param name="UserName">The user the session belongs to.</param>
/// <param name="Client">The client application name.</param>
/// <param name="DeviceName">The device name.</param>
/// <param name="NowPlaying">The name of the item currently playing, if any.</param>
/// <param name="LastActivityDate">The last activity timestamp (ISO 8601).</param>
public sealed record SessionSummary(
    string Id,
    string? UserName,
    string? Client,
    string? DeviceName,
    string? NowPlaying,
    string LastActivityDate);
