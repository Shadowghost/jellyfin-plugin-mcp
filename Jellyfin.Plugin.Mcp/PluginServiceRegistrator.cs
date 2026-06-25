using Jellyfin.Plugin.Mcp.Mcp.Tools;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.Mcp;

/// <summary>
/// Registers the plugin's services with the DI container.
/// </summary>
public class PluginServiceRegistrator : IPluginServiceRegistrator
{
    /// <inheritdoc />
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        // Register the MCP server and its tools into Jellyfin's DI container. The HTTP transport
        // is driven manually by McpController, so WithHttpTransport() is intentionally not called.
        // Tool instances are created from this container, so their constructors can inject any
        // Jellyfin service (ILibraryManager, IUserManager, ISessionManager, IServerApplicationHost).
        serviceCollection
            .AddMcpServer()
            .WithTools<LibraryTools>()
            .WithTools<DiscoveryTools>()
            .WithTools<ServerTools>()
            .WithTools<AdminTools>()
            .WithTools<MonitoringTools>()
            .WithTools<PlaylistTools>()
            .WithTools<PluginManagementTools>()
            .WithTools<UserDataTools>()
            .WithTools<SessionControlTools>()
            .WithTools<MaintenanceTools>();
    }
}
