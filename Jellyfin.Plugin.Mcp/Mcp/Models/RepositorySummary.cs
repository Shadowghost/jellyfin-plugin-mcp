namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A configured plugin repository.
/// </summary>
/// <param name="Name">The repository name.</param>
/// <param name="Url">The repository manifest URL.</param>
/// <param name="Enabled">Whether the repository is enabled.</param>
public sealed record RepositorySummary(string? Name, string? Url, bool Enabled);
