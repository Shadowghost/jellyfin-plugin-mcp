namespace Jellyfin.Plugin.Mcp.Mcp.Models;

/// <summary>
/// A single image attached to an item.
/// </summary>
/// <param name="Type">The image type (e.g. Primary, Backdrop, Logo, Thumb).</param>
/// <param name="Path">The image path or URL.</param>
/// <param name="Width">The image width in pixels, if known (0 if not).</param>
/// <param name="Height">The image height in pixels, if known (0 if not).</param>
public sealed record ImageSummary(string Type, string Path, int Width, int Height);
