namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// An available plugin package from a configured repository.
/// </summary>
/// <param name="Id">The plugin guid (GUID, "N" format).</param>
/// <param name="Name">The plugin name.</param>
/// <param name="Category">The plugin category.</param>
/// <param name="Owner">The plugin owner.</param>
/// <param name="Overview">A short overview.</param>
/// <param name="LatestVersion">The newest available version, if any.</param>
public sealed record PackageSummary(
    string Id,
    string Name,
    string Category,
    string Owner,
    string Overview,
    string? LatestVersion);
