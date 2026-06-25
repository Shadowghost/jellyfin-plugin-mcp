using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Enums;
using Jellyfin.Plugin.Mcp.Mcp.Models;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.TV;
using MediaBrowser.Model.Querying;
using ModelContextProtocol.Server;

namespace Jellyfin.Plugin.Mcp.Mcp.Tools;

/// <summary>
/// MCP tools for content discovery: recently added, continue-watching, next-up, and similar items.
/// </summary>
[McpServerToolType]
public sealed class DiscoveryTools
{
    private readonly ILibraryManager _libraryManager;
    private readonly IUserManager _userManager;
    private readonly ITVSeriesManager _tvSeriesManager;
    private readonly ISimilarItemsManager _similarItemsManager;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiscoveryTools"/> class.
    /// </summary>
    /// <param name="libraryManager">The library manager.</param>
    /// <param name="userManager">The user manager.</param>
    /// <param name="tvSeriesManager">The TV series manager (next-up).</param>
    /// <param name="similarItemsManager">The similar-items manager.</param>
    public DiscoveryTools(
        ILibraryManager libraryManager,
        IUserManager userManager,
        ITVSeriesManager tvSeriesManager,
        ISimilarItemsManager similarItemsManager)
    {
        _libraryManager = libraryManager;
        _userManager = userManager;
        _tvSeriesManager = tvSeriesManager;
        _similarItemsManager = similarItemsManager;
    }

    /// <summary>
    /// Lists recently added items.
    /// </summary>
    /// <param name="userId">The user id whose view of the library to use.</param>
    /// <param name="itemType">Optional item type filter.</param>
    /// <param name="parentId">Optional ancestor id to scope to.</param>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of recently added items.</returns>
    [McpServerTool(Name = "get_latest_items")]
    [Description("List recently added items for a user, newest first. Returns one page; page with startIndex until hasMore is false.")]
    public Page<ItemSummary> GetLatestItems(
        [Description("The user id (GUID) whose library view to use.")] string userId,
        [Description("Optional item type filter, e.g. Movie, Episode, Audio.")] string? itemType = null,
        [Description("Optional ancestor item id (GUID) to restrict to one library or folder.")] string? parentId = null,
        [Description("Zero-based offset of the first item to return.")] int? startIndex = null,
        [Description("Maximum number of items to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireLibraryTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);
        var user = ToolHelpers.ResolveUser(_userManager, userId);

        var query = new InternalItemsQuery(user)
        {
            Recursive = true,
            StartIndex = offset,
            Limit = size,
            EnableTotalRecordCount = true,
            OrderBy = [(ItemSortBy.DateCreated, SortOrder.Descending)],
        };

        if (!string.IsNullOrWhiteSpace(itemType) && Enum.TryParse<BaseItemKind>(itemType, true, out var kind))
        {
            query.IncludeItemTypes = [kind];
        }

        if (!string.IsNullOrWhiteSpace(parentId))
        {
            query.ParentId = ToolHelpers.ParseGuid(parentId, nameof(parentId));
        }

        var result = _libraryManager.GetItemsResult(query);
        var items = result.Items.Select(ToolHelpers.ToSummary).ToList();
        return ToolPaging.From(items, offset, size, result.TotalRecordCount);
    }

    /// <summary>
    /// Lists in-progress items a user can resume.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="itemType">Optional item type filter.</param>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of resumable items.</returns>
    [McpServerTool(Name = "get_resume_items")]
    [Description("List a user's in-progress (continue-watching) items, most recently played first. Returns one page; page with startIndex until hasMore is false.")]
    public Page<ItemSummary> GetResumeItems(
        [Description("The user id (GUID).")] string userId,
        [Description("Optional item type filter, e.g. Movie, Episode.")] string? itemType = null,
        [Description("Zero-based offset of the first item to return.")] int? startIndex = null,
        [Description("Maximum number of items to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireLibraryTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);
        var user = ToolHelpers.ResolveUser(_userManager, userId);

        var query = new InternalItemsQuery(user)
        {
            Recursive = true,
            IsResumable = true,
            StartIndex = offset,
            Limit = size,
            EnableTotalRecordCount = true,
            OrderBy = [(ItemSortBy.DatePlayed, SortOrder.Descending)],
        };

        if (!string.IsNullOrWhiteSpace(itemType) && Enum.TryParse<BaseItemKind>(itemType, true, out var kind))
        {
            query.IncludeItemTypes = [kind];
        }

        var result = _libraryManager.GetItemsResult(query);
        var items = result.Items.Select(ToolHelpers.ToSummary).ToList();
        return ToolPaging.From(items, offset, size, result.TotalRecordCount);
    }

    /// <summary>
    /// Lists the next episodes to watch for a user's in-progress shows.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="seriesId">Optional series id to restrict to one show.</param>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of next-up episodes.</returns>
    [McpServerTool(Name = "get_next_up")]
    [Description("List the next episode to watch for a user's in-progress TV shows. Returns one page; page with startIndex until hasMore is false.")]
    public Page<ItemSummary> GetNextUp(
        [Description("The user id (GUID).")] string userId,
        [Description("Optional series id (GUID) to restrict next-up to a single show.")] string? seriesId = null,
        [Description("Zero-based offset of the first item to return.")] int? startIndex = null,
        [Description("Maximum number of items to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireLibraryTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);
        var user = ToolHelpers.ResolveUser(_userManager, userId);

        var query = new NextUpQuery
        {
            User = user,
            StartIndex = offset,
            Limit = size,
            EnableTotalRecordCount = true,
        };

        if (!string.IsNullOrWhiteSpace(seriesId))
        {
            query.SeriesId = ToolHelpers.ParseGuid(seriesId, nameof(seriesId));
        }

        var result = _tvSeriesManager.GetNextUp(query, new DtoOptions());
        var items = result.Items.Select(ToolHelpers.ToSummary).ToList();
        return ToolPaging.From(items, offset, size, result.TotalRecordCount);
    }

    /// <summary>
    /// Lists items similar to a given item (a ranked top-N, not offset-paginated).
    /// </summary>
    /// <param name="itemId">The item to find similar items for.</param>
    /// <param name="userId">Optional user id whose library view to use.</param>
    /// <param name="limit">Maximum number of similar items to return.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A page of similar items.</returns>
    [McpServerTool(Name = "get_similar_items")]
    [Description("List items similar to a given item, as a ranked top-N list. The limit caps how many are returned; this list is not offset-paginated.")]
    public async Task<Page<ItemSummary>> GetSimilarItems(
        [Description("The item id (GUID) to find similar items for.")] string itemId,
        [Description("Optional user id (GUID) whose library view to use.")] string? userId = null,
        [Description("Maximum number of similar items to return.")] int? limit = null,
        CancellationToken cancellationToken = default)
    {
        var config = McpToolGuard.RequireLibraryTools();
        var (_, size) = ToolPaging.Normalize(0, limit, config);

        var item = _libraryManager.GetItemById(ToolHelpers.ParseGuid(itemId, nameof(itemId)));
        if (item is null)
        {
            return ToolPaging.From(Array.Empty<ItemSummary>(), 0, size, 0);
        }

        var user = ToolHelpers.TryResolveUser(_userManager, userId);
        var libraryOptions = _libraryManager.GetLibraryOptions(item);

        var similar = await _similarItemsManager.GetSimilarItemsAsync(
            item,
            Array.Empty<Guid>(),
            user,
            new DtoOptions(),
            size,
            libraryOptions,
            cancellationToken).ConfigureAwait(false);

        var items = similar.Select(ToolHelpers.ToSummary).ToList();
        return ToolPaging.From(items, 0, size, items.Count);
    }
}
