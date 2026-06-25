namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A concise summary of a library item.
/// </summary>
/// <param name="Id">The item id (GUID, "N" format).</param>
/// <param name="Name">The item name.</param>
/// <param name="Type">The item type.</param>
/// <param name="ProductionYear">The production year, if known.</param>
public sealed record ItemSummary(string Id, string Name, string Type, int? ProductionYear);
