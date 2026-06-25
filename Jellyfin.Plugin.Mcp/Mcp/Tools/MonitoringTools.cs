using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Jellyfin.Data.Queries;
using Jellyfin.Plugin.Mcp.Mcp.Models;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Session;
using MediaBrowser.Model.Activity;
using MediaBrowser.Model.Tasks;
using ModelContextProtocol.Server;

namespace Jellyfin.Plugin.Mcp.Mcp.Tools;

/// <summary>
/// MCP tool that assembles a combined server-status snapshot in a single call.
/// </summary>
[McpServerToolType]
public sealed class MonitoringTools
{
    private readonly IServerApplicationHost _applicationHost;
    private readonly ISessionManager _sessionManager;
    private readonly ITaskManager _taskManager;
    private readonly IActivityManager _activityManager;

    /// <summary>
    /// Initializes a new instance of the <see cref="MonitoringTools"/> class.
    /// </summary>
    /// <param name="applicationHost">The server application host.</param>
    /// <param name="sessionManager">The session manager.</param>
    /// <param name="taskManager">The scheduled-task manager.</param>
    /// <param name="activityManager">The activity-log manager.</param>
    public MonitoringTools(
        IServerApplicationHost applicationHost,
        ISessionManager sessionManager,
        ITaskManager taskManager,
        IActivityManager activityManager)
    {
        _applicationHost = applicationHost;
        _sessionManager = sessionManager;
        _taskManager = taskManager;
        _activityManager = activityManager;
    }

    /// <summary>
    /// Returns a combined snapshot of server state: version info plus optional active sessions,
    /// scheduled-task states, and recent activity.
    /// </summary>
    /// <param name="includeSessions">Whether to include active sessions.</param>
    /// <param name="includeScheduledTasks">Whether to include scheduled-task states.</param>
    /// <param name="includeRecentActivity">Whether to include recent activity-log entries.</param>
    /// <param name="activityLimit">Maximum number of recent activity entries to include.</param>
    /// <returns>The combined status.</returns>
    [McpServerTool(Name = "get_server_status")]
    [Description("Get a combined server snapshot in one call: version info, plus optional active sessions, scheduled-task states, and recent activity. Toggle each section with the include flags.")]
    public async Task<ServerStatus> GetServerStatus(
        [Description("Include active sessions (with now-playing).")] bool includeSessions = true,
        [Description("Include scheduled tasks and their state.")] bool includeScheduledTasks = true,
        [Description("Include recent activity-log entries.")] bool includeRecentActivity = true,
        [Description("Maximum number of recent activity entries to include.")] int? activityLimit = null)
    {
        var config = McpToolGuard.RequireServerTools();

        var info = new ServerInfo(
            _applicationHost.FriendlyName,
            _applicationHost.ApplicationVersionString,
            _applicationHost.SystemId);

        IReadOnlyList<SessionSummary>? sessions = null;
        if (includeSessions)
        {
            sessions = _sessionManager.Sessions.Select(s => new SessionSummary(
                s.Id,
                s.UserName,
                s.Client,
                s.DeviceName,
                s.NowPlayingItem?.Name,
                ToolHelpers.FormatDate(s.LastActivityDate))).ToList();
        }

        IReadOnlyList<ScheduledTaskSummary>? tasks = null;
        if (includeScheduledTasks)
        {
            tasks = _taskManager.ScheduledTasks.Select(t =>
            {
                var last = t.LastExecutionResult;
                return new ScheduledTaskSummary(
                    t.Id,
                    t.Name,
                    t.Description,
                    t.Category,
                    t.State.ToString(),
                    t.CurrentProgress,
                    last?.Status.ToString(),
                    last is null ? null : ToolHelpers.FormatDate(last.EndTimeUtc));
            }).ToList();
        }

        IReadOnlyList<ActivityEntry>? activity = null;
        if (includeRecentActivity)
        {
            var (_, size) = ToolPaging.Normalize(0, activityLimit, config);
            var result = await _activityManager.GetPagedResultAsync(new ActivityLogQuery
            {
                Skip = 0,
                Limit = size,
            }).ConfigureAwait(false);

            activity = result.Items.Select(e => new ActivityEntry(
                e.Id,
                e.Name,
                e.Type,
                e.Severity.ToString(),
                ToolHelpers.FormatDate(e.Date),
                e.UserId == Guid.Empty ? null : e.UserId.ToString("N"),
                e.Overview,
                e.ShortOverview)).ToList();
        }

        return new ServerStatus(info, sessions, tasks, activity);
    }
}
