namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// Basic Jellyfin server information.
/// </summary>
/// <param name="Name">The server's friendly name.</param>
/// <param name="Version">The server version string.</param>
/// <param name="SystemId">The server's unique system id.</param>
public sealed record ServerInfo(string Name, string Version, string SystemId);
