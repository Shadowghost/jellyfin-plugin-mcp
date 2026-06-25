using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Database.Implementations.Enums;
using Jellyfin.Plugin.Mcp.Mcp.Models;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Querying;
using ModelContextProtocol.Server;

namespace Jellyfin.Plugin.Mcp.Mcp.Tools;

/// <summary>
/// MCP tools for querying and inspecting the Jellyfin media library.
/// </summary>
[McpServerToolType]
public sealed class LibraryTools
{
    private readonly ILibraryManager _libraryManager;
    private readonly IUserManager _userManager;
    private readonly IUserDataManager _userDataManager;
    private readonly IMediaSourceManager _mediaSourceManager;

    /// <summary>
    /// Initializes a new instance of the <see cref="LibraryTools"/> class.
    /// </summary>
    /// <param name="libraryManager">The Jellyfin library manager.</param>
    /// <param name="userManager">The user manager.</param>
    /// <param name="userDataManager">The user-data manager.</param>
    /// <param name="mediaSourceManager">The media source manager.</param>
    public LibraryTools(
        ILibraryManager libraryManager,
        IUserManager userManager,
        IUserDataManager userDataManager,
        IMediaSourceManager mediaSourceManager)
    {
        _libraryManager = libraryManager;
        _userManager = userManager;
        _userDataManager = userDataManager;
        _mediaSourceManager = mediaSourceManager;
    }

    /// <summary>
    /// Queries the library with optional filters and sorting, returning one page of results.
    /// </summary>
    /// <param name="searchTerm">Optional name search term.</param>
    /// <param name="itemType">Optional item type filter.</param>
    /// <param name="parentId">Optional ancestor id to scope the search to.</param>
    /// <param name="genre">Optional genre name filter.</param>
    /// <param name="year">Optional production year filter.</param>
    /// <param name="studioId">Optional studio id filter.</param>
    /// <param name="personId">Optional person id filter.</param>
    /// <param name="isPlayed">Optional played filter (requires userId).</param>
    /// <param name="isFavorite">Optional favorite filter (requires userId).</param>
    /// <param name="userId">Optional user id, required by the played/favorite filters.</param>
    /// <param name="sortBy">Optional sort field.</param>
    /// <param name="sortOrder">Optional sort order, Ascending or Descending.</param>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of matching items.</returns>
    [McpServerTool(Name = "query_items")]
    [Description("Query the Jellyfin library with optional filters (name, type, ancestor, genre, year, studio, person, played/favorite) and sorting. Returns one page of items; page with startIndex until hasMore is false.")]
    public Page<ItemSummary> QueryItems(
        [Description("Optional text to search for in item names.")] string? searchTerm = null,
        [Description("Optional item type filter, e.g. Movie, Series, Episode, Audio, MusicAlbum.")] string? itemType = null,
        [Description("Optional ancestor item id (GUID) to restrict the search to one library or folder subtree.")] string? parentId = null,
        [Description("Optional genre name to filter by.")] string? genre = null,
        [Description("Optional production year to filter by.")] int? year = null,
        [Description("Optional studio id (GUID) to filter by.")] string? studioId = null,
        [Description("Optional person id (GUID) to filter by.")] string? personId = null,
        [Description("Optional played/unplayed filter. Requires userId.")] bool? isPlayed = null,
        [Description("Optional favorites-only filter. Requires userId.")] bool? isFavorite = null,
        [Description("Optional user id (GUID); required when filtering by played or favorite.")] string? userId = null,
        [Description("Optional sort field, e.g. SortName, DateCreated, PremiereDate, CommunityRating, ProductionYear, Runtime, Random, PlayCount.")] string? sortBy = null,
        [Description("Optional sort order: Ascending or Descending.")] string? sortOrder = null,
        [Description("Zero-based offset of the first item to return.")] int? startIndex = null,
        [Description("Maximum number of items to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireLibraryTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);

        var user = ToolHelpers.TryResolveUser(_userManager, userId);
        if ((isPlayed.HasValue || isFavorite.HasValue) && user is null)
        {
            throw new ArgumentException("userId is required when filtering by isPlayed or isFavorite.", nameof(userId));
        }

        var query = new InternalItemsQuery
        {
            Recursive = true,
            StartIndex = offset,
            Limit = size,
            EnableTotalRecordCount = true,
            SearchTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm,
            User = user,
            IsPlayed = isPlayed,
            IsFavorite = isFavorite,
            OrderBy = BuildOrderBy(sortBy, sortOrder),
        };

        if (!string.IsNullOrWhiteSpace(itemType) && Enum.TryParse<BaseItemKind>(itemType, true, out var kind))
        {
            query.IncludeItemTypes = [kind];
        }

        if (!string.IsNullOrWhiteSpace(parentId))
        {
            query.ParentId = ToolHelpers.ParseGuid(parentId, nameof(parentId));
        }

        if (!string.IsNullOrWhiteSpace(genre))
        {
            query.Genres = [genre];
        }

        if (year.HasValue)
        {
            query.Years = [year.Value];
        }

        if (!string.IsNullOrWhiteSpace(studioId))
        {
            query.StudioIds = [ToolHelpers.ParseGuid(studioId, nameof(studioId))];
        }

        if (!string.IsNullOrWhiteSpace(personId))
        {
            query.PersonIds = [ToolHelpers.ParseGuid(personId, nameof(personId))];
        }

        var result = _libraryManager.GetItemsResult(query);
        var items = result.Items.Select(ToolHelpers.ToSummary).ToList();
        return ToolPaging.From(items, offset, size, result.TotalRecordCount);
    }

    /// <summary>
    /// Lists the direct children of a folder/container item.
    /// </summary>
    /// <param name="parentId">The parent item id.</param>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of child items.</returns>
    [McpServerTool(Name = "browse_children")]
    [Description("List the direct children of a container item (library, series, season, box set). Returns one page; page with startIndex until hasMore is false.")]
    public Page<ItemSummary> BrowseChildren(
        [Description("The parent item id (GUID).")] string parentId,
        [Description("Zero-based offset of the first child to return.")] int? startIndex = null,
        [Description("Maximum number of children to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireLibraryTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);

        var query = new InternalItemsQuery
        {
            ParentId = ToolHelpers.ParseGuid(parentId, nameof(parentId)),
            Recursive = false,
            StartIndex = offset,
            Limit = size,
            EnableTotalRecordCount = true,
        };

        var result = _libraryManager.GetItemsResult(query);
        var items = result.Items.Select(ToolHelpers.ToSummary).ToList();
        return ToolPaging.From(items, offset, size, result.TotalRecordCount);
    }

    /// <summary>
    /// Gets detailed information about a single item, optionally including a user's playback state.
    /// </summary>
    /// <param name="itemId">The item id.</param>
    /// <param name="userId">Optional user id to include playback state for.</param>
    /// <returns>The item details, or <see langword="null"/> if not found.</returns>
    [McpServerTool(Name = "get_item")]
    [Description("Get detailed information about a single Jellyfin library item by its id. Supply userId to include that user's played/favorite/resume state.")]
    public ItemDetails? GetItem(
        [Description("The item id (GUID).")] string itemId,
        [Description("Optional user id (GUID) to include playback state for.")] string? userId = null)
    {
        McpToolGuard.RequireLibraryTools();

        var item = _libraryManager.GetItemById(ToolHelpers.ParseGuid(itemId, nameof(itemId)));
        if (item is null)
        {
            return null;
        }

        ItemUserData? userData = null;
        var user = ToolHelpers.TryResolveUser(_userManager, userId);
        if (user is not null)
        {
            var data = _userDataManager.GetUserData(user, item);
            if (data is not null)
            {
                userData = new ItemUserData(
                    data.Played,
                    data.IsFavorite,
                    data.PlayCount,
                    data.PlaybackPositionTicks,
                    ToolHelpers.FormatDate(data.LastPlayedDate));
            }
        }

        var people = _libraryManager.GetPeople(item)
            .Select(p => new PersonSummary(p.Name, p.Type.ToString(), string.IsNullOrEmpty(p.Role) ? null : p.Role))
            .ToList();

        var providerIds = item.ProviderIds is { Count: > 0 }
            ? new Dictionary<string, string>(item.ProviderIds)
            : new Dictionary<string, string>();

        return new ItemDetails(
            item.Id.ToString("N"),
            item.Name,
            item.GetType().Name,
            item.ProductionYear,
            item.RunTimeTicks.HasValue ? (int)(item.RunTimeTicks.Value / TimeSpan.TicksPerMinute) : null,
            item.Overview,
            item.Path,
            item.Genres?.ToList() ?? new List<string>(),
            item.Tags?.ToList() ?? new List<string>(),
            people,
            item.OfficialRating,
            item.CommunityRating,
            item.TotalBitrate,
            providerIds,
            userData);
    }

    /// <summary>
    /// Lists the configured Jellyfin libraries (virtual folders).
    /// </summary>
    /// <returns>The configured libraries.</returns>
    [McpServerTool(Name = "list_libraries")]
    [Description("List the configured Jellyfin libraries (virtual folders) with their id, collection type, and folder locations. Use the id with scan_library or as a query ancestor.")]
    public IReadOnlyList<LibrarySummary> ListLibraries()
    {
        McpToolGuard.RequireLibraryTools();

        return _libraryManager.GetVirtualFolders()
            .Select(f => new LibrarySummary(
                f.ItemId,
                f.Name,
                f.CollectionType?.ToString() ?? "Unknown",
                f.Locations ?? Array.Empty<string>()))
            .ToList();
    }

    /// <summary>
    /// Lists the images attached to an item.
    /// </summary>
    /// <param name="itemId">The item id.</param>
    /// <returns>The images.</returns>
    [McpServerTool(Name = "get_item_images")]
    [Description("List the images (artwork) attached to a Jellyfin item, with their type, path, and dimensions.")]
    public IReadOnlyList<ImageSummary> GetItemImages(
        [Description("The item id (GUID).")] string itemId)
    {
        McpToolGuard.RequireLibraryTools();

        var item = _libraryManager.GetItemById(ToolHelpers.ParseGuid(itemId, nameof(itemId)));
        if (item is null)
        {
            return Array.Empty<ImageSummary>();
        }

        return item.ImageInfos
            .Select(i => new ImageSummary(i.Type.ToString(), i.Path, i.Width, i.Height))
            .ToList();
    }

    /// <summary>
    /// Lists the playable media sources (files/versions) for an item.
    /// </summary>
    /// <param name="itemId">The item id.</param>
    /// <returns>The media sources.</returns>
    [McpServerTool(Name = "get_media_sources")]
    [Description("List the playable media sources for a Jellyfin item: container, size, bit rate, and the contained video/audio/subtitle streams.")]
    public IReadOnlyList<MediaSourceSummary> GetMediaSources(
        [Description("The item id (GUID).")] string itemId)
    {
        McpToolGuard.RequireLibraryTools();

        var item = _libraryManager.GetItemById(ToolHelpers.ParseGuid(itemId, nameof(itemId)));
        if (item is null)
        {
            return Array.Empty<MediaSourceSummary>();
        }

        var sources = _mediaSourceManager.GetStaticMediaSources(item, enablePathSubstitution: false);
        return sources.Select(ToMediaSourceSummary).ToList();
    }

    /// <summary>
    /// Gets aggregate item counts across the library, by type.
    /// </summary>
    /// <returns>The counts.</returns>
    [McpServerTool(Name = "get_item_counts")]
    [Description("Get aggregate library item counts by type (movies, series, episodes, albums, songs, artists, box sets).")]
    public LibraryItemCounts GetItemCounts()
    {
        McpToolGuard.RequireLibraryTools();

        return new LibraryItemCounts(
            Count(BaseItemKind.Movie),
            Count(BaseItemKind.Series),
            Count(BaseItemKind.Episode),
            Count(BaseItemKind.MusicAlbum),
            Count(BaseItemKind.Audio),
            Count(BaseItemKind.MusicArtist),
            Count(BaseItemKind.BoxSet));
    }

    /// <summary>
    /// Lists genres with their item counts.
    /// </summary>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of genres.</returns>
    [McpServerTool(Name = "list_genres")]
    [Description("List library genres with the number of items in each. Returns one page; page with startIndex until hasMore is false.")]
    public Page<NamedCount> ListGenres(
        [Description("Zero-based offset of the first genre to return.")] int? startIndex = null,
        [Description("Maximum number of genres to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireLibraryTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);
        var result = _libraryManager.GetGenres(PagedQuery(offset, size));
        return ToCountPage(result, offset, size);
    }

    /// <summary>
    /// Lists studios with their item counts.
    /// </summary>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of studios.</returns>
    [McpServerTool(Name = "list_studios")]
    [Description("List library studios with the number of items in each. Returns one page; page with startIndex until hasMore is false.")]
    public Page<NamedCount> ListStudios(
        [Description("Zero-based offset of the first studio to return.")] int? startIndex = null,
        [Description("Maximum number of studios to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireLibraryTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);
        var result = _libraryManager.GetStudios(PagedQuery(offset, size));
        return ToCountPage(result, offset, size);
    }

    /// <summary>
    /// Lists people (actors, directors, etc.).
    /// </summary>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of people.</returns>
    [McpServerTool(Name = "list_people")]
    [Description("List people (actors, directors, writers) known to the library. Returns one page; page with startIndex until hasMore is false.")]
    public Page<ItemSummary> ListPeople(
        [Description("Zero-based offset of the first person to return.")] int? startIndex = null,
        [Description("Maximum number of people to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireLibraryTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);

        var result = _libraryManager.GetPeopleItems(new InternalPeopleQuery
        {
            StartIndex = offset,
            Limit = size,
        });

        var items = result.Items.Select(ToolHelpers.ToSummary).ToList();
        return ToolPaging.From(items, offset, size, result.TotalRecordCount);
    }

    private static IReadOnlyList<(ItemSortBy OrderBy, SortOrder SortOrder)> BuildOrderBy(string? sortBy, string? sortOrder)
    {
        if (string.IsNullOrWhiteSpace(sortBy) || !Enum.TryParse<ItemSortBy>(sortBy, true, out var field))
        {
            field = ItemSortBy.SortName;
        }

        if (string.IsNullOrWhiteSpace(sortOrder) || !Enum.TryParse<SortOrder>(sortOrder, true, out var order))
        {
            order = SortOrder.Ascending;
        }

        return [(field, order)];
    }

    private static InternalItemsQuery PagedQuery(int offset, int size)
        => new()
        {
            StartIndex = offset,
            Limit = size,
            EnableTotalRecordCount = true,
        };

    private static Page<NamedCount> ToCountPage(QueryResult<(BaseItem Item, ItemCounts ItemCounts)> result, int offset, int size)
    {
        var items = result.Items
            .Select(t => new NamedCount(t.Item.Id.ToString("N"), t.Item.Name, t.ItemCounts.ItemCount))
            .ToList();
        return ToolPaging.From(items, offset, size, result.TotalRecordCount);
    }

    private static MediaSourceSummary ToMediaSourceSummary(MediaSourceInfo source)
    {
        var streams = (source.MediaStreams ?? new List<MediaStream>())
            .Select(s => new MediaStreamSummary(
                s.Type.ToString(),
                s.Codec,
                s.Language,
                s.Width,
                s.Height,
                s.Channels,
                s.BitRate,
                s.IsDefault))
            .ToList();

        return new MediaSourceSummary(
            source.Name,
            source.Container,
            source.Path,
            source.Protocol.ToString(),
            source.Size,
            source.Bitrate,
            source.RunTimeTicks.HasValue ? (int)(source.RunTimeTicks.Value / TimeSpan.TicksPerMinute) : null,
            streams);
    }

    private int Count(BaseItemKind kind)
        => _libraryManager.GetCount(new InternalItemsQuery
        {
            IncludeItemTypes = [kind],
            Recursive = true,
        });
}
