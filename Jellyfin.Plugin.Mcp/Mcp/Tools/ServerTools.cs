using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Jellyfin.Data;
using Jellyfin.Database.Implementations.Enums;
using Jellyfin.Plugin.Mcp.Mcp.Models;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Session;
using ModelContextProtocol.Server;

namespace Jellyfin.Plugin.Mcp.Mcp.Tools;

/// <summary>
/// MCP tools for server administration: server info, users, and active sessions.
/// </summary>
[McpServerToolType]
public sealed class ServerTools
{
    private readonly IServerApplicationHost _applicationHost;
    private readonly IUserManager _userManager;
    private readonly ISessionManager _sessionManager;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServerTools"/> class.
    /// </summary>
    /// <param name="applicationHost">The server application host.</param>
    /// <param name="userManager">The user manager.</param>
    /// <param name="sessionManager">The session manager.</param>
    public ServerTools(
        IServerApplicationHost applicationHost,
        IUserManager userManager,
        ISessionManager sessionManager)
    {
        _applicationHost = applicationHost;
        _userManager = userManager;
        _sessionManager = sessionManager;
    }

    /// <summary>
    /// Gets basic information about this Jellyfin server.
    /// </summary>
    /// <returns>The server information.</returns>
    [McpServerTool(Name = "get_server_info")]
    [Description("Get basic information about this Jellyfin server: friendly name, version, and system id.")]
    public ServerInfo GetServerInfo()
    {
        McpToolGuard.RequireServerTools();

        return new ServerInfo(
            _applicationHost.FriendlyName,
            _applicationHost.ApplicationVersionString,
            _applicationHost.SystemId);
    }

    /// <summary>
    /// Lists the Jellyfin user accounts.
    /// </summary>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of user accounts.</returns>
    [McpServerTool(Name = "list_users")]
    [Description("List the Jellyfin user accounts, including whether each is an administrator and recent activity timestamps. Returns one page; page with startIndex until hasMore is false.")]
    public Page<UserSummary> ListUsers(
        [Description("Zero-based offset of the first user to return.")] int? startIndex = null,
        [Description("Maximum number of users to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireServerTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);

        var all = _userManager.GetUsers().ToList();
        return ToolPaging.Slice(all, offset, size, u => new UserSummary(
            u.Id.ToString("N"),
            u.Username,
            u.HasPermission(PermissionKind.IsAdministrator),
            ToolHelpers.FormatDate(u.LastLoginDate),
            ToolHelpers.FormatDate(u.LastActivityDate)));
    }

    /// <summary>
    /// Lists the currently active playback/control sessions.
    /// </summary>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of active sessions.</returns>
    [McpServerTool(Name = "list_active_sessions")]
    [Description("List the currently active Jellyfin sessions: the user, client/device, and what is being played, if anything. Returns one page; page with startIndex until hasMore is false.")]
    public Page<SessionSummary> ListActiveSessions(
        [Description("Zero-based offset of the first session to return.")] int? startIndex = null,
        [Description("Maximum number of sessions to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireServerTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);

        var all = _sessionManager.Sessions.ToList();
        return ToolPaging.Slice(all, offset, size, s => new SessionSummary(
            s.Id,
            s.UserName,
            s.Client,
            s.DeviceName,
            s.NowPlayingItem?.Name,
            ToolHelpers.FormatDate(s.LastActivityDate)));
    }
}
