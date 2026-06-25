namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// An entry within a playlist.
/// </summary>
/// <param name="PlaylistItemId">The playlist-entry id, required to remove this entry from the playlist.</param>
/// <param name="ItemId">The underlying library item id (GUID, "N" format).</param>
/// <param name="Name">The item name.</param>
/// <param name="Type">The item type.</param>
public sealed record PlaylistEntry(string? PlaylistItemId, string ItemId, string Name, string Type);
