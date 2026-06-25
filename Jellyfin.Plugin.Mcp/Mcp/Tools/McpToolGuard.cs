using System;
using Jellyfin.Plugin.Mcp.Configuration;

namespace Jellyfin.Plugin.Mcp.Mcp.Tools;

/// <summary>
/// Helpers that gate tool execution on the current plugin configuration so that the
/// per-group toggles on the configuration page take effect without a server restart.
/// </summary>
internal static class McpToolGuard
{
    /// <summary>
    /// Gets the current plugin configuration, throwing if the plugin is not loaded.
    /// </summary>
    /// <returns>The current <see cref="PluginConfiguration"/>.</returns>
    public static PluginConfiguration Configuration =>
        Plugin.Instance?.Configuration ?? throw new InvalidOperationException("The MCP plugin is not initialized.");

    /// <summary>
    /// Ensures the library tools are enabled, returning the current configuration.
    /// </summary>
    /// <returns>The current <see cref="PluginConfiguration"/>.</returns>
    public static PluginConfiguration RequireLibraryTools()
    {
        var config = Configuration;
        if (!config.EnableLibraryTools)
        {
            throw new InvalidOperationException("Library tools are disabled in the MCP plugin configuration.");
        }

        return config;
    }

    /// <summary>
    /// Ensures the server tools are enabled, returning the current configuration.
    /// </summary>
    /// <returns>The current <see cref="PluginConfiguration"/>.</returns>
    public static PluginConfiguration RequireServerTools()
    {
        var config = Configuration;
        if (!config.EnableServerTools)
        {
            throw new InvalidOperationException("Server tools are disabled in the MCP plugin configuration.");
        }

        return config;
    }

    /// <summary>
    /// Ensures the state-changing (write) tools are enabled, returning the current configuration.
    /// </summary>
    /// <returns>The current <see cref="PluginConfiguration"/>.</returns>
    public static PluginConfiguration RequireWriteTools()
    {
        var config = Configuration;
        if (!config.EnableWriteTools)
        {
            throw new InvalidOperationException("Write tools are disabled in the MCP plugin configuration.");
        }

        return config;
    }
}
