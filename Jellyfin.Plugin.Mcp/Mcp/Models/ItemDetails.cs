using System.Collections.Generic;

namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// Detailed information about a library item.
/// </summary>
/// <param name="Id">The item id (GUID, "N" format).</param>
/// <param name="Name">The item name.</param>
/// <param name="Type">The item type.</param>
/// <param name="ProductionYear">The production year, if known.</param>
/// <param name="RuntimeMinutes">The runtime in minutes, if known.</param>
/// <param name="Overview">The item overview / synopsis.</param>
/// <param name="Path">The file system path, if any.</param>
/// <param name="Genres">The item genres.</param>
/// <param name="Tags">The item tags.</param>
/// <param name="People">The people credited on the item.</param>
/// <param name="OfficialRating">The official content rating, if any.</param>
/// <param name="CommunityRating">The community rating (e.g. IMDb-style 0-10), if any.</param>
/// <param name="BitRateBitsPerSecond">The total media bit rate in bits per second, if known.</param>
/// <param name="ProviderIds">External provider ids (e.g. Tmdb, Imdb, Tvdb) keyed by provider name.</param>
/// <param name="UserData">The requesting user's playback state, if a userId was supplied.</param>
public sealed record ItemDetails(
    string Id,
    string Name,
    string Type,
    int? ProductionYear,
    int? RuntimeMinutes,
    string? Overview,
    string? Path,
    IReadOnlyList<string> Genres,
    IReadOnlyList<string> Tags,
    IReadOnlyList<PersonSummary> People,
    string? OfficialRating,
    float? CommunityRating,
    int? BitRateBitsPerSecond,
    IReadOnlyDictionary<string, string> ProviderIds,
    ItemUserData? UserData);
