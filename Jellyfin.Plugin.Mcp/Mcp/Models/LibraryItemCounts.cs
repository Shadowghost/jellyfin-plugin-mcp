namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// Aggregate item counts across the whole library, by type.
/// </summary>
/// <param name="Movies">Number of movies.</param>
/// <param name="Series">Number of TV series.</param>
/// <param name="Episodes">Number of TV episodes.</param>
/// <param name="MusicAlbums">Number of music albums.</param>
/// <param name="Songs">Number of audio tracks.</param>
/// <param name="MusicArtists">Number of music artists.</param>
/// <param name="BoxSets">Number of collections (box sets).</param>
public sealed record LibraryItemCounts(
    int Movies,
    int Series,
    int Episodes,
    int MusicAlbums,
    int Songs,
    int MusicArtists,
    int BoxSets);
