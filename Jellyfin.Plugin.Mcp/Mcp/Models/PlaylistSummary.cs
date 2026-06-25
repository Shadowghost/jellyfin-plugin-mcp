namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A summary of a playlist.
/// </summary>
/// <param name="Id">The playlist id (GUID, "N" format).</param>
/// <param name="Name">The playlist name.</param>
/// <param name="ItemCount">The number of items in the playlist.</param>
public sealed record PlaylistSummary(string Id, string Name, int ItemCount);
