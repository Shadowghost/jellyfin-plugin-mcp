namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A person credited on an item.
/// </summary>
/// <param name="Name">The person's name.</param>
/// <param name="Type">The credit type (Actor, Director, Writer, etc.).</param>
/// <param name="Role">The role played, if any (e.g. character name).</param>
public sealed record PersonSummary(string Name, string Type, string? Role);
