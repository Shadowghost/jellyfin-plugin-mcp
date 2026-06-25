using System;
using System.Collections.Generic;
using System.Linq;
using Jellyfin.Plugin.Mcp.Configuration;
using Jellyfin.Plugin.Mcp.Mcp.Models;

namespace Jellyfin.Plugin.Mcp.Mcp.Tools;

/// <summary>
/// Helpers for applying the plugin's pagination convention to tool results.
/// </summary>
internal static class ToolPaging
{
    /// <summary>
    /// Clamps the requested paging window against the configured defaults and ceiling.
    /// </summary>
    /// <param name="startIndex">The requested zero-based offset (negative is treated as 0).</param>
    /// <param name="limit">The requested page size (null uses the configured default).</param>
    /// <param name="config">The plugin configuration providing the default and maximum page size.</param>
    /// <returns>The normalized (offset, limit) pair.</returns>
    public static (int StartIndex, int Limit) Normalize(int? startIndex, int? limit, PluginConfiguration config)
    {
        var offset = startIndex is null || startIndex.Value < 0 ? 0 : startIndex.Value;

        var maxPageSize = config.MaxPageSize < 1 ? 1 : config.MaxPageSize;
        var size = limit ?? config.DefaultPageSize;
        if (size < 1)
        {
            size = 1;
        }

        if (size > maxPageSize)
        {
            size = maxPageSize;
        }

        return (offset, size);
    }

    /// <summary>
    /// Builds a <see cref="Page{T}"/> from a query that already applied the offset/limit at the
    /// data layer and reported a total record count.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="items">The items for this page.</param>
    /// <param name="startIndex">The offset this page started at.</param>
    /// <param name="limit">The applied page size.</param>
    /// <param name="totalRecordCount">The total number of records across all pages.</param>
    /// <returns>The page.</returns>
    public static Page<T> From<T>(IReadOnlyList<T> items, int startIndex, int limit, int totalRecordCount)
    {
        var returned = items.Count;
        return new Page<T>(items, startIndex, limit, totalRecordCount, returned, startIndex + returned < totalRecordCount);
    }

    /// <summary>
    /// Builds a <see cref="Page{T}"/> from an in-memory sequence by slicing it. Use only for
    /// inherently small result sets (e.g. ranked similar items, devices) that the data layer
    /// does not page directly.
    /// </summary>
    /// <typeparam name="TSource">The source element type.</typeparam>
    /// <typeparam name="TResult">The projected element type.</typeparam>
    /// <param name="source">The full source sequence.</param>
    /// <param name="startIndex">The offset to slice from.</param>
    /// <param name="limit">The page size.</param>
    /// <param name="selector">Projection applied to the sliced elements.</param>
    /// <returns>The page.</returns>
    public static Page<TResult> Slice<TSource, TResult>(
        IReadOnlyList<TSource> source,
        int startIndex,
        int limit,
        Func<TSource, TResult> selector)
    {
        var items = source.Skip(startIndex).Take(limit).Select(selector).ToList();
        return From<TResult>(items, startIndex, limit, source.Count);
    }
}
