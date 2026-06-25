namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A summary of a known client device.
/// </summary>
/// <param name="Id">The device id.</param>
/// <param name="Name">The device name (custom name if set, otherwise reported name).</param>
/// <param name="AppName">The client application name.</param>
/// <param name="AppVersion">The client application version.</param>
/// <param name="LastUserName">The last user seen on the device.</param>
/// <param name="LastActivityDate">When the device was last active (ISO 8601), if known.</param>
public sealed record DeviceSummary(
    string? Id,
    string? Name,
    string? AppName,
    string? AppVersion,
    string? LastUserName,
    string? LastActivityDate);
