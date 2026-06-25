namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A user's playback state for an item.
/// </summary>
/// <param name="Played">Whether the user has marked the item played.</param>
/// <param name="IsFavorite">Whether the item is one of the user's favorites.</param>
/// <param name="PlayCount">How many times the user has played the item.</param>
/// <param name="PlaybackPositionTicks">The saved resume position, in ticks.</param>
/// <param name="LastPlayedDate">When the user last played the item (ISO 8601), if ever.</param>
public sealed record ItemUserData(
    bool Played,
    bool IsFavorite,
    int PlayCount,
    long PlaybackPositionTicks,
    string? LastPlayedDate);
