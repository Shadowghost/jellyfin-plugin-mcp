namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A single entry from the server activity log.
/// </summary>
/// <param name="Id">The entry id.</param>
/// <param name="Name">The entry headline.</param>
/// <param name="Type">The entry type/key.</param>
/// <param name="Severity">The log severity.</param>
/// <param name="Date">When the entry was logged (ISO 8601).</param>
/// <param name="UserId">The associated user id (GUID, "N" format), or null if none.</param>
/// <param name="Overview">The long overview, if any.</param>
/// <param name="ShortOverview">The short overview, if any.</param>
public sealed record ActivityEntry(
    long Id,
    string Name,
    string Type,
    string Severity,
    string Date,
    string? UserId,
    string? Overview,
    string? ShortOverview);
