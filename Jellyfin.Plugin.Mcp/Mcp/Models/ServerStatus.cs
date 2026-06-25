using System.Collections.Generic;

namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A combined snapshot of server state, assembled in a single call. Sections are
/// <see langword="null"/> when the caller opts out of them.
/// </summary>
/// <param name="Info">Basic server information (always included).</param>
/// <param name="ActiveSessions">Active sessions, when requested.</param>
/// <param name="ScheduledTasks">Scheduled tasks and their state, when requested.</param>
/// <param name="RecentActivity">The most recent activity-log entries, when requested.</param>
public sealed record ServerStatus(
    ServerInfo Info,
    IReadOnlyList<SessionSummary>? ActiveSessions,
    IReadOnlyList<ScheduledTaskSummary>? ScheduledTasks,
    IReadOnlyList<ActivityEntry>? RecentActivity);
