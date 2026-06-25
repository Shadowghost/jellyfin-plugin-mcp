using System.Collections.Generic;

namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A playable media source (file/version) for an item.
/// </summary>
/// <param name="Name">The media source name.</param>
/// <param name="Container">The container format, if known.</param>
/// <param name="Path">The file system path, if known.</param>
/// <param name="Protocol">The protocol (e.g. File, Http).</param>
/// <param name="SizeBytes">The file size in bytes, if known.</param>
/// <param name="BitRate">The overall bit rate in bits per second, if known.</param>
/// <param name="RuntimeMinutes">The runtime in minutes, if known.</param>
/// <param name="Streams">The contained streams.</param>
public sealed record MediaSourceSummary(
    string Name,
    string? Container,
    string? Path,
    string Protocol,
    long? SizeBytes,
    int? BitRate,
    int? RuntimeMinutes,
    IReadOnlyList<MediaStreamSummary> Streams);
