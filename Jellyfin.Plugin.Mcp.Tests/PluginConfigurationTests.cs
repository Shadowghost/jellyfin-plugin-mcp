using Jellyfin.Plugin.Mcp.Configuration;
using Xunit;

namespace Jellyfin.Plugin.Mcp.Tests;

public class PluginConfigurationTests
{
    [Fact]
    public void Defaults_EnableAllToolGroups()
    {
        var config = new PluginConfiguration();

        Assert.True(config.EnableLibraryTools);
        Assert.True(config.EnableServerTools);
        Assert.True(config.EnableWriteTools);
        Assert.Equal(50, config.DefaultPageSize);
        Assert.Equal(200, config.MaxPageSize);
    }
}
