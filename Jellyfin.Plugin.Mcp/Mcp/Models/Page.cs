using System.Collections.Generic;

namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A single page of results from a list tool. Uses offset-based pagination so a client can
/// request the next page by setting <c>startIndex</c> to <c>StartIndex + Returned</c> until
/// <see cref="HasMore"/> is <see langword="false"/>.
/// </summary>
/// <typeparam name="T">The element type.</typeparam>
/// <param name="Items">The items in this page.</param>
/// <param name="StartIndex">The zero-based offset this page started at.</param>
/// <param name="Limit">The maximum page size that was applied.</param>
/// <param name="TotalRecordCount">The total number of records across all pages.</param>
/// <param name="Returned">The number of items actually returned in this page.</param>
/// <param name="HasMore">Whether more records exist after this page.</param>
public sealed record Page<T>(
    IReadOnlyList<T> Items,
    int StartIndex,
    int Limit,
    int TotalRecordCount,
    int Returned,
    bool HasMore);
