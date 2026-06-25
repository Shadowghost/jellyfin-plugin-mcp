using System;
using System.Globalization;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Plugin.Mcp.Mcp.Models;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;

namespace Jellyfin.Plugin.Mcp.Mcp.Tools;

/// <summary>
/// Shared mapping and argument-parsing helpers for MCP tools.
/// </summary>
internal static class ToolHelpers
{
    /// <summary>
    /// Maps a library item to a concise summary.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The summary.</returns>
    public static ItemSummary ToSummary(BaseItem item)
        => new(item.Id.ToString("N"), item.Name, item.GetType().Name, item.ProductionYear);

    /// <summary>
    /// Parses a GUID argument, throwing a descriptive <see cref="ArgumentException"/> on failure.
    /// </summary>
    /// <param name="value">The string value.</param>
    /// <param name="paramName">The parameter name for the error message.</param>
    /// <returns>The parsed GUID.</returns>
    public static Guid ParseGuid(string value, string paramName)
    {
        if (!Guid.TryParse(value, out var id))
        {
            throw new ArgumentException($"{paramName} must be a valid GUID.", paramName);
        }

        return id;
    }

    /// <summary>
    /// Resolves a required user id to a <see cref="User"/>, throwing if missing or unknown.
    /// </summary>
    /// <param name="userManager">The user manager.</param>
    /// <param name="userId">The user id (GUID).</param>
    /// <returns>The resolved user.</returns>
    public static User ResolveUser(IUserManager userManager, string userId)
    {
        var id = ParseGuid(userId, nameof(userId));
        return userManager.GetUserById(id)
               ?? throw new ArgumentException($"No user exists with id {userId}.", nameof(userId));
    }

    /// <summary>
    /// Resolves an optional user id to a <see cref="User"/>, or <see langword="null"/> if not supplied.
    /// </summary>
    /// <param name="userManager">The user manager.</param>
    /// <param name="userId">The user id (GUID), or null/empty.</param>
    /// <returns>The resolved user, or <see langword="null"/>.</returns>
    public static User? TryResolveUser(IUserManager userManager, string? userId)
        => string.IsNullOrWhiteSpace(userId) ? null : ResolveUser(userManager, userId);

    /// <summary>
    /// Formats a nullable timestamp as a round-trip (ISO 8601) string.
    /// </summary>
    /// <param name="value">The timestamp.</param>
    /// <returns>The formatted value, or null.</returns>
    public static string? FormatDate(DateTime? value)
        => value?.ToString("o", CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats a timestamp as a round-trip (ISO 8601) string.
    /// </summary>
    /// <param name="value">The timestamp.</param>
    /// <returns>The formatted value.</returns>
    public static string FormatDate(DateTime value)
        => value.ToString("o", CultureInfo.InvariantCulture);
}
