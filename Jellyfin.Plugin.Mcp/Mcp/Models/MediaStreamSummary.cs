namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A single stream (video, audio, subtitle) within a media source.
/// </summary>
/// <param name="Type">The stream type (Video, Audio, Subtitle, etc.).</param>
/// <param name="Codec">The codec, if known.</param>
/// <param name="Language">The language, if known.</param>
/// <param name="Width">The width in pixels (video), if known.</param>
/// <param name="Height">The height in pixels (video), if known.</param>
/// <param name="Channels">The channel count (audio), if known.</param>
/// <param name="BitRate">The bit rate in bits per second, if known.</param>
/// <param name="IsDefault">Whether this is the default stream of its type.</param>
public sealed record MediaStreamSummary(
    string Type,
    string? Codec,
    string? Language,
    int? Width,
    int? Height,
    int? Channels,
    int? BitRate,
    bool IsDefault);
