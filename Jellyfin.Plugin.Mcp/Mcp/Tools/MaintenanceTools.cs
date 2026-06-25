using System;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.Mcp.Mcp.Models;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.IO;
using MediaBrowser.Model.Tasks;
using ModelContextProtocol.Server;

namespace Jellyfin.Plugin.Mcp.Mcp.Tools;

/// <summary>
/// MCP write tools that trigger library maintenance. Gated on EnableWriteTools.
/// </summary>
[McpServerToolType]
public sealed class MaintenanceTools
{
    private readonly ILibraryManager _libraryManager;
    private readonly ITaskManager _taskManager;
    private readonly IProviderManager _providerManager;
    private readonly IFileSystem _fileSystem;

    /// <summary>
    /// Initializes a new instance of the <see cref="MaintenanceTools"/> class.
    /// </summary>
    /// <param name="libraryManager">The library manager.</param>
    /// <param name="taskManager">The scheduled-task manager.</param>
    /// <param name="providerManager">The provider manager (metadata refresh).</param>
    /// <param name="fileSystem">The file system abstraction.</param>
    public MaintenanceTools(
        ILibraryManager libraryManager,
        ITaskManager taskManager,
        IProviderManager providerManager,
        IFileSystem fileSystem)
    {
        _libraryManager = libraryManager;
        _taskManager = taskManager;
        _providerManager = providerManager;
        _fileSystem = fileSystem;
    }

    /// <summary>
    /// Queues a full library scan.
    /// </summary>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "trigger_library_scan")]
    [Description("Queue a scan of all libraries to pick up new and changed media.")]
    public WriteResult TriggerLibraryScan()
    {
        McpToolGuard.RequireWriteTools();
        _libraryManager.QueueLibraryScan();
        return new WriteResult(true, "Queued a full library scan.");
    }

    /// <summary>
    /// Scans a single library for new and changed media.
    /// </summary>
    /// <param name="libraryId">The library (virtual folder) id, from list_libraries.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "scan_library")]
    [Description("Scan a single library (virtual folder) for new and changed media. Use the id from list_libraries.")]
    public async Task<WriteResult> ScanLibrary(
        [Description("The library id (GUID), from list_libraries.")] string libraryId,
        CancellationToken cancellationToken = default)
    {
        McpToolGuard.RequireWriteTools();

        var item = _libraryManager.GetItemById(ToolHelpers.ParseGuid(libraryId, nameof(libraryId)))
                   ?? throw new ArgumentException($"No item exists with id {libraryId}.", nameof(libraryId));

        if (item is not Folder folder)
        {
            throw new ArgumentException($"Item {libraryId} is not a library/folder that can be scanned.", nameof(libraryId));
        }

        await folder.ValidateChildren(new Progress<double>(), cancellationToken).ConfigureAwait(false);
        return new WriteResult(true, $"Scanned library '{folder.Name}'.");
    }

    /// <summary>
    /// Runs a scheduled task immediately.
    /// </summary>
    /// <param name="taskId">The task id (from list_scheduled_tasks).</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "run_scheduled_task")]
    [Description("Run a scheduled task immediately by its id (from list_scheduled_tasks).")]
    public async Task<WriteResult> RunScheduledTask(
        [Description("The scheduled task id.")] string taskId)
    {
        McpToolGuard.RequireWriteTools();

        var task = _taskManager.ScheduledTasks
            .FirstOrDefault(t => string.Equals(t.Id, taskId, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"No scheduled task exists with id {taskId}.", nameof(taskId));

        await _taskManager.Execute(task, new TaskOptions()).ConfigureAwait(false);
        return new WriteResult(true, $"Started task '{task.Name}'.");
    }

    /// <summary>
    /// Queues a metadata refresh for a single item.
    /// </summary>
    /// <param name="itemId">The item id.</param>
    /// <param name="replaceAllMetadata">Whether to replace existing metadata rather than fill gaps.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "refresh_item_metadata")]
    [Description("Queue a metadata refresh for a single item. Set replaceAllMetadata to overwrite existing metadata instead of only filling gaps.")]
    public WriteResult RefreshItemMetadata(
        [Description("The item id (GUID).")] string itemId,
        [Description("True to replace all metadata and images; false to only fill missing fields.")] bool replaceAllMetadata = false)
    {
        McpToolGuard.RequireWriteTools();

        var item = _libraryManager.GetItemById(ToolHelpers.ParseGuid(itemId, nameof(itemId)))
                   ?? throw new ArgumentException($"No item exists with id {itemId}.", nameof(itemId));

        var options = new MetadataRefreshOptions(new DirectoryService(_fileSystem))
        {
            MetadataRefreshMode = replaceAllMetadata ? MetadataRefreshMode.FullRefresh : MetadataRefreshMode.Default,
            ImageRefreshMode = replaceAllMetadata ? MetadataRefreshMode.FullRefresh : MetadataRefreshMode.Default,
            ReplaceAllMetadata = replaceAllMetadata,
            ReplaceAllImages = replaceAllMetadata,
        };

        _providerManager.QueueRefresh(item.Id, options, RefreshPriority.High);
        return new WriteResult(true, $"Queued metadata refresh for '{item.Name}'.");
    }
}
