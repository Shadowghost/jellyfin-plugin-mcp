namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A summary of a Jellyfin scheduled task.
/// </summary>
/// <param name="Id">The task id.</param>
/// <param name="Name">The task name.</param>
/// <param name="Description">The task description.</param>
/// <param name="Category">The task category.</param>
/// <param name="State">The current state (Idle, Running, Cancelling).</param>
/// <param name="ProgressPercent">Current progress percentage when running, if available.</param>
/// <param name="LastResultStatus">The status of the last execution, if any.</param>
/// <param name="LastEndTime">When the task last finished (ISO 8601), if ever.</param>
public sealed record ScheduledTaskSummary(
    string Id,
    string Name,
    string Description,
    string Category,
    string State,
    double? ProgressPercent,
    string? LastResultStatus,
    string? LastEndTime);
