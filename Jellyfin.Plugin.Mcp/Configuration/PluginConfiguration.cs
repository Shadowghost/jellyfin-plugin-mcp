using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.Mcp.Configuration;

/// <summary>
/// Plugin configuration for the MCP Server plugin.
/// </summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>
    /// Gets or sets a value indicating whether the read-only library tools (query/browse items,
    /// item lookup, library/genre/studio listing, discovery) are exposed to MCP clients.
    /// </summary>
    public bool EnableLibraryTools { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the read-only server-administration tools
    /// (server info, users, sessions, scheduled tasks, activity log, plugins, devices) are exposed.
    /// </summary>
    public bool EnableServerTools { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether state-changing tools are exposed. These include
    /// marking items played/favorite, setting playback position, remote-controlling sessions, and
    /// triggering library scans and metadata refreshes.
    /// </summary>
    public bool EnableWriteTools { get; set; } = true;

    /// <summary>
    /// Gets or sets the default page size applied when a list tool's caller does not specify one.
    /// </summary>
    public int DefaultPageSize { get; set; } = 50;

    /// <summary>
    /// Gets or sets the maximum page size a list tool will honor. Requests for a larger page are
    /// clamped to this value, bounding the size of any single response to an MCP client.
    /// </summary>
    public int MaxPageSize { get; set; } = 200;
}
