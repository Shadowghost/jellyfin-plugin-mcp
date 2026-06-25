using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Jellyfin.Plugin.Mcp.Mcp.Models;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Playlists;
using MediaBrowser.Model.Playlists;
using ModelContextProtocol.Server;

namespace Jellyfin.Plugin.Mcp.Mcp.Tools;

/// <summary>
/// MCP tools for managing playlists. Listing and inspection are read-only (library group);
/// creation, deletion, and modification are write operations (write group).
/// </summary>
[McpServerToolType]
public sealed class PlaylistTools
{
    private readonly IPlaylistManager _playlistManager;
    private readonly ILibraryManager _libraryManager;
    private readonly IUserManager _userManager;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlaylistTools"/> class.
    /// </summary>
    /// <param name="playlistManager">The playlist manager.</param>
    /// <param name="libraryManager">The library manager.</param>
    /// <param name="userManager">The user manager.</param>
    public PlaylistTools(
        IPlaylistManager playlistManager,
        ILibraryManager libraryManager,
        IUserManager userManager)
    {
        _playlistManager = playlistManager;
        _libraryManager = libraryManager;
        _userManager = userManager;
    }

    /// <summary>
    /// Lists a user's playlists.
    /// </summary>
    /// <param name="userId">The user id whose playlists to list.</param>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of playlists.</returns>
    [McpServerTool(Name = "list_playlists")]
    [Description("List a user's playlists with their item counts. Returns one page; page with startIndex until hasMore is false.")]
    public Page<PlaylistSummary> ListPlaylists(
        [Description("The user id (GUID) whose playlists to list.")] string userId,
        [Description("Zero-based offset of the first playlist to return.")] int? startIndex = null,
        [Description("Maximum number of playlists to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireLibraryTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);
        var user = ToolHelpers.ResolveUser(_userManager, userId);

        var all = _playlistManager.GetPlaylists(user.Id).ToList();
        return ToolPaging.Slice(all, offset, size, p => new PlaylistSummary(
            p.Id.ToString("N"),
            p.Name,
            p.GetManageableItems().Count));
    }

    /// <summary>
    /// Lists the entries in a playlist, including the playlist-item ids needed for removal.
    /// </summary>
    /// <param name="playlistId">The playlist id.</param>
    /// <param name="userId">The user id whose view to use.</param>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of playlist entries.</returns>
    [McpServerTool(Name = "get_playlist_items")]
    [Description("List the entries in a playlist. Each entry includes its playlistItemId, which is required to remove it via remove_from_playlist. Returns one page; page with startIndex until hasMore is false.")]
    public Page<PlaylistEntry> GetPlaylistItems(
        [Description("The playlist id (GUID).")] string playlistId,
        [Description("The user id (GUID) whose view to use.")] string userId,
        [Description("Zero-based offset of the first entry to return.")] int? startIndex = null,
        [Description("Maximum number of entries to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireLibraryTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);
        var user = ToolHelpers.ResolveUser(_userManager, userId);

        var playlist = _playlistManager.GetPlaylistForUser(ToolHelpers.ParseGuid(playlistId, nameof(playlistId)), user.Id)
                       ?? throw new ArgumentException($"No playlist exists with id {playlistId}.", nameof(playlistId));

        var entries = playlist.GetManageableItems().ToList();
        return ToolPaging.Slice(entries, offset, size, t => new PlaylistEntry(
            t.Item1.ItemId?.ToString("N", CultureInfo.InvariantCulture),
            t.Item2.Id.ToString("N"),
            t.Item2.Name,
            t.Item2.GetType().Name));
    }

    /// <summary>
    /// Creates a playlist.
    /// </summary>
    /// <param name="userId">The owning user id.</param>
    /// <param name="name">The playlist name.</param>
    /// <param name="itemIds">Optional initial item ids.</param>
    /// <returns>The created playlist.</returns>
    [McpServerTool(Name = "create_playlist")]
    [Description("Create a playlist for a user, optionally seeded with item ids. Returns the new playlist.")]
    public async Task<PlaylistSummary> CreatePlaylist(
        [Description("The owning user id (GUID).")] string userId,
        [Description("The playlist name.")] string name,
        [Description("Optional initial item ids (GUIDs) to add.")] string[]? itemIds = null)
    {
        McpToolGuard.RequireWriteTools();
        var user = ToolHelpers.ResolveUser(_userManager, userId);

        var result = await _playlistManager.CreatePlaylist(new PlaylistCreationRequest
        {
            Name = name,
            UserId = user.Id,
            ItemIdList = ParseIds(itemIds),
        }).ConfigureAwait(false);

        var count = itemIds?.Length ?? 0;
        return new PlaylistSummary(result.Id, name, count);
    }

    /// <summary>
    /// Deletes a playlist.
    /// </summary>
    /// <param name="playlistId">The playlist id.</param>
    /// <param name="userId">The owning user id.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "delete_playlist")]
    [Description("Delete a playlist.")]
    public WriteResult DeletePlaylist(
        [Description("The playlist id (GUID).")] string playlistId,
        [Description("The owning user id (GUID).")] string userId)
    {
        McpToolGuard.RequireWriteTools();
        var user = ToolHelpers.ResolveUser(_userManager, userId);

        var playlist = _playlistManager.GetPlaylistForUser(ToolHelpers.ParseGuid(playlistId, nameof(playlistId)), user.Id)
                       ?? throw new ArgumentException($"No playlist exists with id {playlistId}.", nameof(playlistId));

        _libraryManager.DeleteItem(playlist, new DeleteOptions { DeleteFileLocation = true });
        return new WriteResult(true, $"Deleted playlist '{playlist.Name}'.");
    }

    /// <summary>
    /// Adds and/or removes items from a playlist in a single operation.
    /// </summary>
    /// <param name="playlistId">The playlist id.</param>
    /// <param name="userId">The owning user id.</param>
    /// <param name="addItemIds">Item ids to add.</param>
    /// <param name="removeEntryIds">Playlist-entry ids (playlistItemId) to remove.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "modify_playlist")]
    [Description("Add and/or remove items from a playlist in one call. addItemIds are library item ids; removeEntryIds are playlistItemId values from get_playlist_items.")]
    public async Task<WriteResult> ModifyPlaylist(
        [Description("The playlist id (GUID).")] string playlistId,
        [Description("The owning user id (GUID).")] string userId,
        [Description("Item ids (GUIDs) to add to the playlist.")] string[]? addItemIds = null,
        [Description("Playlist-entry ids (playlistItemId) to remove, from get_playlist_items.")] string[]? removeEntryIds = null)
    {
        McpToolGuard.RequireWriteTools();
        var user = ToolHelpers.ResolveUser(_userManager, userId);
        var id = ToolHelpers.ParseGuid(playlistId, nameof(playlistId));

        var added = 0;
        var removed = 0;

        var toAdd = ParseIds(addItemIds);
        if (toAdd.Count > 0)
        {
            await _playlistManager.AddItemToPlaylistAsync(id, toAdd, null, user.Id).ConfigureAwait(false);
            added = toAdd.Count;
        }

        if (removeEntryIds is { Length: > 0 })
        {
            await _playlistManager.RemoveItemFromPlaylistAsync(playlistId, removeEntryIds).ConfigureAwait(false);
            removed = removeEntryIds.Length;
        }

        return new WriteResult(true, $"Added {added} and removed {removed} item(s).");
    }

    private static IReadOnlyList<Guid> ParseIds(string[]? ids)
        => ids is null ? Array.Empty<Guid>() : ids.Select(i => ToolHelpers.ParseGuid(i, "itemIds")).ToList();
}
