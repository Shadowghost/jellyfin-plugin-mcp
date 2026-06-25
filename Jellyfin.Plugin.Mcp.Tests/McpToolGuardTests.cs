using System;
using System.IO;
using Jellyfin.Plugin.Mcp;
using Jellyfin.Plugin.Mcp.Configuration;
using Jellyfin.Plugin.Mcp.Mcp.Tools;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Model.Serialization;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.Mcp.Tests;

public class McpToolGuardTests
{
    private static Plugin CreatePlugin()
    {
        var appPaths = Substitute.For<IApplicationPaths>();
        appPaths.PluginConfigurationsPath.Returns(Path.GetTempPath());

        var xmlSerializer = Substitute.For<IXmlSerializer>();
        // Return a fresh config rather than touching disk.
        xmlSerializer
            .DeserializeFromFile(typeof(PluginConfiguration), Arg.Any<string>())
            .Returns(_ => new PluginConfiguration());

        // The constructor sets Plugin.Instance, which the guard reads.
        return new Plugin(appPaths, xmlSerializer);
    }

    [Fact]
    public void RequireLibraryTools_ReturnsConfig_WhenEnabled()
    {
        var plugin = CreatePlugin();
        plugin.Configuration.EnableLibraryTools = true;

        var config = McpToolGuard.RequireLibraryTools();

        Assert.Same(plugin.Configuration, config);
    }

    [Fact]
    public void RequireLibraryTools_Throws_WhenDisabled()
    {
        var plugin = CreatePlugin();
        plugin.Configuration.EnableLibraryTools = false;

        Assert.Throws<InvalidOperationException>(McpToolGuard.RequireLibraryTools);
    }

    [Fact]
    public void RequireServerTools_Throws_WhenDisabled()
    {
        var plugin = CreatePlugin();
        plugin.Configuration.EnableServerTools = false;

        Assert.Throws<InvalidOperationException>(McpToolGuard.RequireServerTools);
    }

    [Fact]
    public void RequireWriteTools_Throws_WhenDisabled()
    {
        var plugin = CreatePlugin();
        plugin.Configuration.EnableWriteTools = false;

        Assert.Throws<InvalidOperationException>(McpToolGuard.RequireWriteTools);
    }

    [Fact]
    public void RequireWriteTools_ReturnsConfig_WhenEnabled()
    {
        var plugin = CreatePlugin();
        plugin.Configuration.EnableWriteTools = true;

        var config = McpToolGuard.RequireWriteTools();

        Assert.Same(plugin.Configuration, config);
    }
}
