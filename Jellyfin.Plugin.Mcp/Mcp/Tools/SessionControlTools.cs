using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.Mcp.Mcp.Models;
using MediaBrowser.Controller.Session;
using MediaBrowser.Model.Session;
using ModelContextProtocol.Server;

namespace Jellyfin.Plugin.Mcp.Mcp.Tools;

/// <summary>
/// MCP write tools that remote-control active sessions. Gated on EnableWriteTools.
/// </summary>
[McpServerToolType]
public sealed class SessionControlTools
{
    private readonly ISessionManager _sessionManager;

    /// <summary>
    /// Initializes a new instance of the <see cref="SessionControlTools"/> class.
    /// </summary>
    /// <param name="sessionManager">The session manager.</param>
    public SessionControlTools(ISessionManager sessionManager)
    {
        _sessionManager = sessionManager;
    }

    /// <summary>
    /// Sends a playback-control command to a session.
    /// </summary>
    /// <param name="sessionId">The target session id.</param>
    /// <param name="command">The command (Stop, Pause, Unpause, NextTrack, PreviousTrack, Seek, Rewind, FastForward).</param>
    /// <param name="seekPositionTicks">The seek position in ticks (only for Seek).</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "send_playstate_command")]
    [Description("Send a playback-control command (Stop, Pause, Unpause, NextTrack, PreviousTrack, Seek, Rewind, FastForward) to an active session.")]
    public async Task<WriteResult> SendPlaystateCommand(
        [Description("The target session id (from list_active_sessions).")] string sessionId,
        [Description("The command: Stop, Pause, Unpause, NextTrack, PreviousTrack, Seek, Rewind, or FastForward.")] string command,
        [Description("Seek position in ticks (10,000,000 ticks = 1 second). Used only with the Seek command.")] long? seekPositionTicks = null,
        CancellationToken cancellationToken = default)
    {
        McpToolGuard.RequireWriteTools();

        if (!Enum.TryParse<PlaystateCommand>(command, true, out var playstateCommand))
        {
            throw new ArgumentException($"Unknown playstate command '{command}'.", nameof(command));
        }

        var request = new PlaystateRequest
        {
            Command = playstateCommand,
            SeekPositionTicks = seekPositionTicks,
        };

        await _sessionManager.SendPlaystateCommand(string.Empty, sessionId, request, cancellationToken).ConfigureAwait(false);
        return new WriteResult(true, $"Sent {playstateCommand} to session {sessionId}.");
    }

    /// <summary>
    /// Displays a message on a session's client.
    /// </summary>
    /// <param name="sessionId">The target session id.</param>
    /// <param name="header">The message header.</param>
    /// <param name="text">The message body.</param>
    /// <param name="timeoutMs">Optional display timeout in milliseconds.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "send_message_to_session")]
    [Description("Display a text message on the client of an active session.")]
    public async Task<WriteResult> SendMessageToSession(
        [Description("The target session id (from list_active_sessions).")] string sessionId,
        [Description("The message header/title.")] string header,
        [Description("The message body text.")] string text,
        [Description("Optional auto-dismiss timeout in milliseconds.")] long? timeoutMs = null,
        CancellationToken cancellationToken = default)
    {
        McpToolGuard.RequireWriteTools();

        var command = new MessageCommand
        {
            Header = header,
            Text = text,
            TimeoutMs = timeoutMs,
        };

        await _sessionManager.SendMessageCommand(string.Empty, sessionId, command, cancellationToken).ConfigureAwait(false);
        return new WriteResult(true, $"Sent message to session {sessionId}.");
    }

    /// <summary>
    /// Starts playback of an item on a session (casting).
    /// </summary>
    /// <param name="sessionId">The target session id.</param>
    /// <param name="itemId">The item id to play.</param>
    /// <param name="playCommand">How to enqueue (PlayNow, PlayNext, PlayLast).</param>
    /// <param name="startPositionTicks">Optional start position in ticks.</param>
    /// <param name="userId">Optional controlling user id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "play_item_on_session")]
    [Description("Start playback of an item on an active session (cast to a device). playCommand is PlayNow, PlayNext, or PlayLast.")]
    public async Task<WriteResult> PlayItemOnSession(
        [Description("The target session id (from list_active_sessions).")] string sessionId,
        [Description("The item id (GUID) to play.")] string itemId,
        [Description("How to enqueue: PlayNow, PlayNext, PlayLast, PlayInstantMix, or PlayShuffle. Defaults to PlayNow.")] string? playCommand = null,
        [Description("Optional start position in ticks (10,000,000 ticks = 1 second).")] long? startPositionTicks = null,
        [Description("Optional controlling user id (GUID).")] string? userId = null,
        CancellationToken cancellationToken = default)
    {
        McpToolGuard.RequireWriteTools();

        if (string.IsNullOrWhiteSpace(playCommand) || !Enum.TryParse<PlayCommand>(playCommand, true, out var command))
        {
            command = PlayCommand.PlayNow;
        }

        var request = new PlayRequest
        {
            ItemIds = [ToolHelpers.ParseGuid(itemId, nameof(itemId))],
            PlayCommand = command,
            StartPositionTicks = startPositionTicks,
            ControllingUserId = string.IsNullOrWhiteSpace(userId) ? Guid.Empty : ToolHelpers.ParseGuid(userId, nameof(userId)),
        };

        await _sessionManager.SendPlayCommand(string.Empty, sessionId, request, cancellationToken).ConfigureAwait(false);
        return new WriteResult(true, $"Sent {command} for item {itemId} to session {sessionId}.");
    }

    /// <summary>
    /// Sends a general remote-control command to a session.
    /// </summary>
    /// <param name="sessionId">The target session id.</param>
    /// <param name="command">The general command name.</param>
    /// <param name="arguments">Optional command arguments (string key/value pairs).</param>
    /// <param name="userId">Optional controlling user id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "send_general_command")]
    [Description("Send a general remote-control command to an active session. Navigation and toggles need no arguments: " +
        "MoveUp, MoveDown, MoveLeft, MoveRight, PageUp, PageDown, PreviousLetter, NextLetter, Select, Back, GoHome, " +
        "GoToSettings, GoToSearch, Guide, ToggleOsd, ToggleContextMenu, ToggleFullscreen, ToggleMute, ToggleStats, " +
        "VolumeUp, VolumeDown, Mute, Unmute, ChannelUp, ChannelDown, TakeScreenshot. Argument-taking commands: SetVolume " +
        "(arguments Volume=0-100), SetAudioStreamIndex/SetSubtitleStreamIndex (Index), SetRepeatMode (RepeatMode=RepeatNone|RepeatAll|RepeatOne), " +
        "SetShuffleQueue (ShuffleMode=Sorted|Shuffle), SendString (String), DisplayMessage (Header, Text). For SetVolume, audio/subtitle " +
        "streams, and navigating a client to an item, prefer the dedicated set_session_volume, set_audio_stream_index, " +
        "set_subtitle_stream_index, and display_content_on_session tools.")]
    public async Task<WriteResult> SendGeneralCommand(
        [Description("The target session id (from list_active_sessions).")] string sessionId,
        [Description("The general command name (e.g. GoHome, ToggleMute, VolumeUp, SetVolume).")] string command,
        [Description("Optional command arguments as string key/value pairs (e.g. { \"Volume\": \"50\" }).")] Dictionary<string, string>? arguments = null,
        [Description("Optional controlling user id (GUID).")] string? userId = null,
        CancellationToken cancellationToken = default)
    {
        McpToolGuard.RequireWriteTools();

        var generalCommand = BuildCommand(command, arguments, userId);
        await _sessionManager.SendGeneralCommand(string.Empty, sessionId, generalCommand, cancellationToken).ConfigureAwait(false);
        return new WriteResult(true, $"Sent {generalCommand.Name} to session {sessionId}.");
    }

    /// <summary>
    /// Sets the absolute output volume of a session's client.
    /// </summary>
    /// <param name="sessionId">The target session id.</param>
    /// <param name="volume">The volume level (0-100).</param>
    /// <param name="userId">Optional controlling user id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "set_session_volume")]
    [Description("Set the absolute output volume (0-100) of an active session's client.")]
    public async Task<WriteResult> SetSessionVolume(
        [Description("The target session id (from list_active_sessions).")] string sessionId,
        [Description("The volume level, from 0 (muted) to 100 (maximum).")] int volume,
        [Description("Optional controlling user id (GUID).")] string? userId = null,
        CancellationToken cancellationToken = default)
    {
        McpToolGuard.RequireWriteTools();

        if (volume < 0 || volume > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(volume), volume, "Volume must be between 0 and 100.");
        }

        var generalCommand = BuildCommand(
            nameof(GeneralCommandType.SetVolume),
            new Dictionary<string, string> { ["Volume"] = volume.ToString(CultureInfo.InvariantCulture) },
            userId);

        await _sessionManager.SendGeneralCommand(string.Empty, sessionId, generalCommand, cancellationToken).ConfigureAwait(false);
        return new WriteResult(true, $"Set volume to {volume} on session {sessionId}.");
    }

    /// <summary>
    /// Selects the active audio stream on a session's client.
    /// </summary>
    /// <param name="sessionId">The target session id.</param>
    /// <param name="index">The audio stream index.</param>
    /// <param name="userId">Optional controlling user id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "set_audio_stream_index")]
    [Description("Select the active audio stream (by media-stream index, from get_media_sources) on an active session.")]
    public async Task<WriteResult> SetAudioStreamIndex(
        [Description("The target session id (from list_active_sessions).")] string sessionId,
        [Description("The audio stream index (from the item's media streams).")] int index,
        [Description("Optional controlling user id (GUID).")] string? userId = null,
        CancellationToken cancellationToken = default)
    {
        McpToolGuard.RequireWriteTools();

        var generalCommand = BuildCommand(
            nameof(GeneralCommandType.SetAudioStreamIndex),
            new Dictionary<string, string> { ["Index"] = index.ToString(CultureInfo.InvariantCulture) },
            userId);

        await _sessionManager.SendGeneralCommand(string.Empty, sessionId, generalCommand, cancellationToken).ConfigureAwait(false);
        return new WriteResult(true, $"Set audio stream index to {index} on session {sessionId}.");
    }

    /// <summary>
    /// Selects the active subtitle stream on a session's client.
    /// </summary>
    /// <param name="sessionId">The target session id.</param>
    /// <param name="index">The subtitle stream index (-1 to disable subtitles).</param>
    /// <param name="userId">Optional controlling user id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "set_subtitle_stream_index")]
    [Description("Select the active subtitle stream (by media-stream index, from get_media_sources) on an active session. Pass -1 to turn subtitles off.")]
    public async Task<WriteResult> SetSubtitleStreamIndex(
        [Description("The target session id (from list_active_sessions).")] string sessionId,
        [Description("The subtitle stream index, or -1 to disable subtitles.")] int index,
        [Description("Optional controlling user id (GUID).")] string? userId = null,
        CancellationToken cancellationToken = default)
    {
        McpToolGuard.RequireWriteTools();

        var generalCommand = BuildCommand(
            nameof(GeneralCommandType.SetSubtitleStreamIndex),
            new Dictionary<string, string> { ["Index"] = index.ToString(CultureInfo.InvariantCulture) },
            userId);

        await _sessionManager.SendGeneralCommand(string.Empty, sessionId, generalCommand, cancellationToken).ConfigureAwait(false);
        return new WriteResult(true, $"Set subtitle stream index to {index} on session {sessionId}.");
    }

    /// <summary>
    /// Navigates a session's client UI to an item's detail page (without starting playback).
    /// </summary>
    /// <param name="sessionId">The target session id.</param>
    /// <param name="itemId">The item id to display.</param>
    /// <param name="itemName">Optional item name (shown by some clients).</param>
    /// <param name="itemType">Optional item type (e.g. Movie, Series).</param>
    /// <param name="userId">Optional controlling user id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "display_content_on_session")]
    [Description("Navigate an active session's client UI to an item's detail page, without starting playback (use play_item_on_session to actually play).")]
    public async Task<WriteResult> DisplayContentOnSession(
        [Description("The target session id (from list_active_sessions).")] string sessionId,
        [Description("The item id (GUID) to display.")] string itemId,
        [Description("Optional item name (some clients display it).")] string? itemName = null,
        [Description("Optional item type (e.g. Movie, Series, Episode).")] string? itemType = null,
        [Description("Optional controlling user id (GUID).")] string? userId = null,
        CancellationToken cancellationToken = default)
    {
        McpToolGuard.RequireWriteTools();

        // Validate the id shape even though DisplayContent takes it as a string argument.
        var parsedItemId = ToolHelpers.ParseGuid(itemId, nameof(itemId));

        var args = new Dictionary<string, string> { ["ItemId"] = parsedItemId.ToString("N") };
        if (!string.IsNullOrWhiteSpace(itemName))
        {
            args["ItemName"] = itemName;
        }

        if (!string.IsNullOrWhiteSpace(itemType))
        {
            args["ItemType"] = itemType;
        }

        var generalCommand = BuildCommand(nameof(GeneralCommandType.DisplayContent), args, userId);
        await _sessionManager.SendGeneralCommand(string.Empty, sessionId, generalCommand, cancellationToken).ConfigureAwait(false);
        return new WriteResult(true, $"Displayed item {itemId} on session {sessionId}.");
    }

    /// <summary>
    /// Builds a <see cref="GeneralCommand"/> from a command name, optional arguments, and controlling user.
    /// </summary>
    /// <param name="command">The command name; must match a <see cref="GeneralCommandType"/> value.</param>
    /// <param name="arguments">Optional command arguments.</param>
    /// <param name="userId">Optional controlling user id.</param>
    /// <returns>The constructed command.</returns>
    private static GeneralCommand BuildCommand(string command, Dictionary<string, string>? arguments, string? userId)
    {
        if (!Enum.TryParse<GeneralCommandType>(command, true, out var commandType))
        {
            throw new ArgumentException($"Unknown general command '{command}'.", nameof(command));
        }

        var generalCommand = new GeneralCommand
        {
            Name = commandType,
            ControllingUserId = string.IsNullOrWhiteSpace(userId) ? Guid.Empty : ToolHelpers.ParseGuid(userId, nameof(userId)),
        };

        if (arguments is not null)
        {
            foreach (var (key, value) in arguments)
            {
                generalCommand.Arguments[key] = value;
            }
        }

        return generalCommand;
    }
}
