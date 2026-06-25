using System;
using System.ComponentModel;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Plugin.Mcp.Mcp.Models;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using ModelContextProtocol.Server;

namespace Jellyfin.Plugin.Mcp.Mcp.Tools;

/// <summary>
/// MCP write tools that modify a user's playback state for an item. Gated on EnableWriteTools.
/// </summary>
[McpServerToolType]
public sealed class UserDataTools
{
    private readonly ILibraryManager _libraryManager;
    private readonly IUserManager _userManager;
    private readonly IUserDataManager _userDataManager;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserDataTools"/> class.
    /// </summary>
    /// <param name="libraryManager">The library manager.</param>
    /// <param name="userManager">The user manager.</param>
    /// <param name="userDataManager">The user-data manager.</param>
    public UserDataTools(
        ILibraryManager libraryManager,
        IUserManager userManager,
        IUserDataManager userDataManager)
    {
        _libraryManager = libraryManager;
        _userManager = userManager;
        _userDataManager = userDataManager;
    }

    /// <summary>
    /// Marks an item played for a user.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="itemId">The item id.</param>
    /// <returns>The updated playback state.</returns>
    [McpServerTool(Name = "mark_played")]
    [Description("Mark an item as played for a user. Returns the updated playback state.")]
    public ItemUserData MarkPlayed(
        [Description("The user id (GUID) to act on behalf of.")] string userId,
        [Description("The item id (GUID).")] string itemId)
        => Apply(userId, itemId, new UpdateUserItemDataDto { Played = true }, UserDataSaveReason.TogglePlayed);

    /// <summary>
    /// Marks an item unplayed for a user.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="itemId">The item id.</param>
    /// <returns>The updated playback state.</returns>
    [McpServerTool(Name = "mark_unplayed")]
    [Description("Mark an item as unplayed for a user. Returns the updated playback state.")]
    public ItemUserData MarkUnplayed(
        [Description("The user id (GUID) to act on behalf of.")] string userId,
        [Description("The item id (GUID).")] string itemId)
        => Apply(userId, itemId, new UpdateUserItemDataDto { Played = false }, UserDataSaveReason.TogglePlayed);

    /// <summary>
    /// Sets or clears an item's favorite flag for a user.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="itemId">The item id.</param>
    /// <param name="isFavorite">Whether the item should be a favorite.</param>
    /// <returns>The updated playback state.</returns>
    [McpServerTool(Name = "set_favorite")]
    [Description("Set or clear an item's favorite flag for a user. Returns the updated playback state.")]
    public ItemUserData SetFavorite(
        [Description("The user id (GUID) to act on behalf of.")] string userId,
        [Description("The item id (GUID).")] string itemId,
        [Description("True to favorite the item, false to unfavorite it.")] bool isFavorite)
        => Apply(userId, itemId, new UpdateUserItemDataDto { IsFavorite = isFavorite }, UserDataSaveReason.UpdateUserData);

    /// <summary>
    /// Sets a user's saved playback (resume) position for an item.
    /// </summary>
    /// <param name="userId">The user id.</param>
    /// <param name="itemId">The item id.</param>
    /// <param name="positionTicks">The resume position in ticks (10,000,000 per second).</param>
    /// <returns>The updated playback state.</returns>
    [McpServerTool(Name = "set_playback_position")]
    [Description("Set a user's saved resume position for an item, in ticks (10,000,000 ticks per second). Returns the updated playback state.")]
    public ItemUserData SetPlaybackPosition(
        [Description("The user id (GUID) to act on behalf of.")] string userId,
        [Description("The item id (GUID).")] string itemId,
        [Description("The resume position in ticks (10,000,000 ticks = 1 second).")] long positionTicks)
        => Apply(userId, itemId, new UpdateUserItemDataDto { PlaybackPositionTicks = positionTicks }, UserDataSaveReason.PlaybackProgress);

    private ItemUserData Apply(string userId, string itemId, UpdateUserItemDataDto dto, UserDataSaveReason reason)
    {
        McpToolGuard.RequireWriteTools();

        var user = ToolHelpers.ResolveUser(_userManager, userId);
        var item = _libraryManager.GetItemById(ToolHelpers.ParseGuid(itemId, nameof(itemId)))
                   ?? throw new ArgumentException($"No item exists with id {itemId}.", nameof(itemId));

        _userDataManager.SaveUserData(user, item, dto, reason);

        var data = _userDataManager.GetUserData(user, item);
        if (data is null)
        {
            return new ItemUserData(false, false, 0, 0, null);
        }

        return new ItemUserData(
            data.Played,
            data.IsFavorite,
            data.PlayCount,
            data.PlaybackPositionTicks,
            ToolHelpers.FormatDate(data.LastPlayedDate));
    }
}
