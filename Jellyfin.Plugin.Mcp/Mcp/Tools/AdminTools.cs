using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Queries;
using Jellyfin.Plugin.Mcp.Mcp.Models;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Controller.Devices;
using MediaBrowser.Model.Activity;
using MediaBrowser.Model.Tasks;
using ModelContextProtocol.Server;

namespace Jellyfin.Plugin.Mcp.Mcp.Tools;

/// <summary>
/// MCP tools for read-only server administration: scheduled tasks, activity log, plugins, devices.
/// </summary>
[McpServerToolType]
public sealed class AdminTools
{
    private readonly ITaskManager _taskManager;
    private readonly IActivityManager _activityManager;
    private readonly IPluginManager _pluginManager;
    private readonly IDeviceManager _deviceManager;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminTools"/> class.
    /// </summary>
    /// <param name="taskManager">The scheduled-task manager.</param>
    /// <param name="activityManager">The activity-log manager.</param>
    /// <param name="pluginManager">The plugin manager.</param>
    /// <param name="deviceManager">The device manager.</param>
    public AdminTools(
        ITaskManager taskManager,
        IActivityManager activityManager,
        IPluginManager pluginManager,
        IDeviceManager deviceManager)
    {
        _taskManager = taskManager;
        _activityManager = activityManager;
        _pluginManager = pluginManager;
        _deviceManager = deviceManager;
    }

    /// <summary>
    /// Lists the server's scheduled tasks and their current state.
    /// </summary>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of scheduled tasks.</returns>
    [McpServerTool(Name = "list_scheduled_tasks")]
    [Description("List the server's scheduled tasks with their state and last-run result. Returns one page; page with startIndex until hasMore is false.")]
    public Page<ScheduledTaskSummary> ListScheduledTasks(
        [Description("Zero-based offset of the first task to return.")] int? startIndex = null,
        [Description("Maximum number of tasks to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireServerTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);

        var all = _taskManager.ScheduledTasks.ToList();
        return ToolPaging.Slice(all, offset, size, ToSummary);
    }

    /// <summary>
    /// Gets the current state of a single scheduled task.
    /// </summary>
    /// <param name="taskId">The task id.</param>
    /// <returns>The task summary, or <see langword="null"/> if not found.</returns>
    [McpServerTool(Name = "get_task_status")]
    [Description("Get the current state and last-run result of a single scheduled task by its id.")]
    public ScheduledTaskSummary? GetTaskStatus(
        [Description("The scheduled task id.")] string taskId)
    {
        McpToolGuard.RequireServerTools();

        var task = _taskManager.ScheduledTasks
            .FirstOrDefault(t => string.Equals(t.Id, taskId, StringComparison.OrdinalIgnoreCase));
        return task is null ? null : ToSummary(task);
    }

    /// <summary>
    /// Returns a page of the server activity log, newest first.
    /// </summary>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of activity-log entries.</returns>
    [McpServerTool(Name = "get_activity_log")]
    [Description("Read the server activity log, newest first. Returns one page; page with startIndex until hasMore is false.")]
    public async Task<Page<ActivityEntry>> GetActivityLog(
        [Description("Zero-based offset of the first entry to return.")] int? startIndex = null,
        [Description("Maximum number of entries to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireServerTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);

        var result = await _activityManager.GetPagedResultAsync(new ActivityLogQuery
        {
            Skip = offset,
            Limit = size,
        }).ConfigureAwait(false);

        var items = result.Items.Select(e => new ActivityEntry(
            e.Id,
            e.Name,
            e.Type,
            e.Severity.ToString(),
            ToolHelpers.FormatDate(e.Date),
            e.UserId == Guid.Empty ? null : e.UserId.ToString("N"),
            e.Overview,
            e.ShortOverview)).ToList();

        return ToolPaging.From(items, offset, size, result.TotalRecordCount);
    }

    /// <summary>
    /// Lists installed plugins.
    /// </summary>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of plugins.</returns>
    [McpServerTool(Name = "list_plugins")]
    [Description("List installed plugins with their version and status. Returns one page; page with startIndex until hasMore is false.")]
    public Page<PluginSummary> ListPlugins(
        [Description("Zero-based offset of the first plugin to return.")] int? startIndex = null,
        [Description("Maximum number of plugins to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireServerTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);

        var all = _pluginManager.Plugins.ToList();
        return ToolPaging.Slice(all, offset, size, p => new PluginSummary(
            p.Id.ToString("N"),
            p.Name,
            p.Manifest.Version,
            p.Manifest.Status.ToString(),
            p.IsEnabledAndSupported));
    }

    /// <summary>
    /// Lists known client devices.
    /// </summary>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <returns>A page of devices.</returns>
    [McpServerTool(Name = "list_devices")]
    [Description("List client devices known to the server, with their app and last activity. Returns one page; page with startIndex until hasMore is false.")]
    public Page<DeviceSummary> ListDevices(
        [Description("Zero-based offset of the first device to return.")] int? startIndex = null,
        [Description("Maximum number of devices to return.")] int? limit = null)
    {
        var config = McpToolGuard.RequireServerTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);

        var result = _deviceManager.GetDeviceInfos(new DeviceQuery
        {
            Skip = offset,
            Limit = size,
        });

        var items = result.Items.Select(d => new DeviceSummary(
            d.Id,
            string.IsNullOrEmpty(d.CustomName) ? d.Name : d.CustomName,
            d.AppName,
            d.AppVersion,
            d.LastUserName,
            ToolHelpers.FormatDate(d.DateLastActivity))).ToList();

        return ToolPaging.From(items, offset, size, result.TotalRecordCount);
    }

    private static ScheduledTaskSummary ToSummary(IScheduledTaskWorker task)
    {
        var last = task.LastExecutionResult;
        return new ScheduledTaskSummary(
            task.Id,
            task.Name,
            task.Description,
            task.Category,
            task.State.ToString(),
            task.CurrentProgress,
            last?.Status.ToString(),
            last is null ? null : ToolHelpers.FormatDate(last.EndTimeUtc));
    }
}
