using System.Collections.Generic;

namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A summary of a configured library (virtual folder).
/// </summary>
/// <param name="Id">The library's item id (GUID), usable with scan_library and as a query ancestor.</param>
/// <param name="Name">The library name.</param>
/// <param name="CollectionType">The collection type (e.g. movies, tvshows, music).</param>
/// <param name="Locations">The folder locations backing the library.</param>
public sealed record LibrarySummary(string Id, string Name, string CollectionType, IReadOnlyList<string> Locations);
