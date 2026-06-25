using System;
using System.ComponentModel;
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
}
