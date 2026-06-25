namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A summary of an installed plugin.
/// </summary>
/// <param name="Id">The plugin id (GUID, "N" format).</param>
/// <param name="Name">The plugin name.</param>
/// <param name="Version">The installed version.</param>
/// <param name="Status">The plugin status (e.g. Active, Disabled, Malfunctioned).</param>
/// <param name="Enabled">Whether the plugin is enabled and supported.</param>
public sealed record PluginSummary(string Id, string Name, string Version, string Status, bool Enabled);
