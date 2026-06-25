namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A named library entity (genre, studio, person) with the number of items associated with it.
/// </summary>
/// <param name="Id">The entity id (GUID, "N" format).</param>
/// <param name="Name">The entity name.</param>
/// <param name="ItemCount">The number of items associated with the entity.</param>
public sealed record NamedCount(string Id, string Name, int ItemCount);
