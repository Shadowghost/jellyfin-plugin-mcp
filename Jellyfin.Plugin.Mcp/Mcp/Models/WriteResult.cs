namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// The result of a state-changing tool that does not return a domain object.
/// </summary>
/// <param name="Success">Whether the operation was accepted.</param>
/// <param name="Message">A human-readable description of what happened.</param>
public sealed record WriteResult(bool Success, string Message);
