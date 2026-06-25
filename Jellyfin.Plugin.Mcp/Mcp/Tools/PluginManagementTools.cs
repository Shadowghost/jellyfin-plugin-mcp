using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.Mcp.Mcp.Models;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Common.Updates;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Model.Updates;
using ModelContextProtocol.Server;

namespace Jellyfin.Plugin.Mcp.Mcp.Tools;

/// <summary>
/// MCP tools for managing plugin repositories and plugins. Listing/searching are read-only
/// (server group); repository changes, installs, uninstalls, and enable/disable are write
/// operations (write group).
/// </summary>
[McpServerToolType]
public sealed class PluginManagementTools
{
    private readonly IInstallationManager _installationManager;
    private readonly IPluginManager _pluginManager;
    private readonly IServerConfigurationManager _configurationManager;

    /// <summary>
    /// Initializes a new instance of the <see cref="PluginManagementTools"/> class.
    /// </summary>
    /// <param name="installationManager">The installation manager.</param>
    /// <param name="pluginManager">The plugin manager.</param>
    /// <param name="configurationManager">The server configuration manager.</param>
    public PluginManagementTools(
        IInstallationManager installationManager,
        IPluginManager pluginManager,
        IServerConfigurationManager configurationManager)
    {
        _installationManager = installationManager;
        _pluginManager = pluginManager;
        _configurationManager = configurationManager;
    }

    /// <summary>
    /// Lists the configured plugin repositories.
    /// </summary>
    /// <returns>The repositories.</returns>
    [McpServerTool(Name = "list_repositories")]
    [Description("List the configured plugin repositories (name, URL, enabled).")]
    public IReadOnlyList<RepositorySummary> ListRepositories()
    {
        McpToolGuard.RequireServerTools();
        return _configurationManager.Configuration.PluginRepositories
            .Select(r => new RepositorySummary(r.Name, r.Url, r.Enabled))
            .ToList();
    }

    /// <summary>
    /// Searches available plugin packages across configured repositories.
    /// </summary>
    /// <param name="searchTerm">Optional name filter.</param>
    /// <param name="startIndex">Zero-based page offset.</param>
    /// <param name="limit">Page size.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A page of available packages.</returns>
    [McpServerTool(Name = "search_packages")]
    [Description("Search plugin packages available from the configured repositories. Returns one page; page with startIndex until hasMore is false.")]
    public async Task<Page<PackageSummary>> SearchPackages(
        [Description("Optional text to filter package names by.")] string? searchTerm = null,
        [Description("Zero-based offset of the first package to return.")] int? startIndex = null,
        [Description("Maximum number of packages to return.")] int? limit = null,
        CancellationToken cancellationToken = default)
    {
        var config = McpToolGuard.RequireServerTools();
        var (offset, size) = ToolPaging.Normalize(startIndex, limit, config);

        var packages = await _installationManager.GetAvailablePackages(cancellationToken).ConfigureAwait(false);
        IEnumerable<PackageInfo> filtered = packages;
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            filtered = packages.Where(p => p.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));
        }

        return ToolPaging.Slice(filtered.ToList(), offset, size, ToPackageSummary);
    }

    /// <summary>
    /// Adds a plugin repository.
    /// </summary>
    /// <param name="name">The repository name.</param>
    /// <param name="url">The repository manifest URL.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "add_repository")]
    [Description("Add a plugin repository by name and manifest URL.")]
    public WriteResult AddRepository(
        [Description("The repository name.")] string name,
        [Description("The repository manifest URL.")] string url)
    {
        McpToolGuard.RequireWriteTools();

        var repositories = _configurationManager.Configuration.PluginRepositories.ToList();
        if (repositories.Any(r => string.Equals(r.Url, url, StringComparison.OrdinalIgnoreCase)))
        {
            return new WriteResult(false, $"A repository with URL {url} already exists.");
        }

        repositories.Add(new RepositoryInfo { Name = name, Url = url, Enabled = true });
        _configurationManager.Configuration.PluginRepositories = repositories.ToArray();
        _configurationManager.SaveConfiguration();
        return new WriteResult(true, $"Added repository '{name}'.");
    }

    /// <summary>
    /// Removes a plugin repository by URL.
    /// </summary>
    /// <param name="url">The repository manifest URL to remove.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "remove_repository")]
    [Description("Remove a plugin repository by its manifest URL.")]
    public WriteResult RemoveRepository(
        [Description("The repository manifest URL to remove.")] string url)
    {
        McpToolGuard.RequireWriteTools();

        var repositories = _configurationManager.Configuration.PluginRepositories.ToList();
        var removed = repositories.RemoveAll(r => string.Equals(r.Url, url, StringComparison.OrdinalIgnoreCase));
        if (removed == 0)
        {
            return new WriteResult(false, $"No repository with URL {url} was found.");
        }

        _configurationManager.Configuration.PluginRepositories = repositories.ToArray();
        _configurationManager.SaveConfiguration();
        return new WriteResult(true, $"Removed {removed} repository entry/entries.");
    }

    /// <summary>
    /// Installs a plugin from the configured repositories.
    /// </summary>
    /// <param name="name">The plugin name.</param>
    /// <param name="version">Optional specific version to install.</param>
    /// <param name="repositoryUrl">Optional repository URL to restrict the search to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "install_plugin")]
    [Description("Install a plugin by name from the configured repositories. Optionally pin a version or restrict to a repository URL.")]
    public async Task<WriteResult> InstallPlugin(
        [Description("The plugin name (as listed by search_packages).")] string name,
        [Description("Optional specific version to install; omit for the newest compatible version.")] string? version = null,
        [Description("Optional repository URL to restrict the search to.")] string? repositoryUrl = null,
        CancellationToken cancellationToken = default)
    {
        McpToolGuard.RequireWriteTools();

        IEnumerable<PackageInfo> packages = await _installationManager.GetAvailablePackages(cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrEmpty(repositoryUrl))
        {
            packages = packages.Where(p => p.Versions.Any(v => string.Equals(v.RepositoryUrl, repositoryUrl, StringComparison.OrdinalIgnoreCase)));
        }

        var package = _installationManager.GetCompatibleVersions(
                packages,
                name,
                Guid.Empty,
                specificVersion: string.IsNullOrEmpty(version) ? null : Version.Parse(version))
            .FirstOrDefault();

        if (package is null)
        {
            return new WriteResult(false, $"No compatible package named '{name}' was found.");
        }

        await _installationManager.InstallPackage(package, cancellationToken).ConfigureAwait(false);
        return new WriteResult(true, $"Installed '{package.Name}' {package.Version}. A server restart may be required.");
    }

    /// <summary>
    /// Uninstalls an installed plugin.
    /// </summary>
    /// <param name="pluginId">The plugin id.</param>
    /// <param name="version">Optional specific version.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "uninstall_plugin")]
    [Description("Uninstall an installed plugin by its id.")]
    public WriteResult UninstallPlugin(
        [Description("The plugin id (GUID).")] string pluginId,
        [Description("Optional specific version; omit to target the installed version.")] string? version = null)
    {
        McpToolGuard.RequireWriteTools();

        var plugin = ResolvePlugin(pluginId, version);
        _installationManager.UninstallPlugin(plugin);
        return new WriteResult(true, $"Uninstalled '{plugin.Name}'. A server restart may be required.");
    }

    /// <summary>
    /// Disables (deactivates) an installed plugin.
    /// </summary>
    /// <param name="pluginId">The plugin id.</param>
    /// <param name="version">Optional specific version.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "disable_plugin")]
    [Description("Disable (deactivate) an installed plugin by its id. Takes effect after a server restart.")]
    public WriteResult DisablePlugin(
        [Description("The plugin id (GUID).")] string pluginId,
        [Description("Optional specific version; omit to target the installed version.")] string? version = null)
    {
        McpToolGuard.RequireWriteTools();

        var plugin = ResolvePlugin(pluginId, version);
        _pluginManager.DisablePlugin(plugin);
        return new WriteResult(true, $"Disabled '{plugin.Name}'. Restart the server to apply.");
    }

    /// <summary>
    /// Enables a disabled plugin.
    /// </summary>
    /// <param name="pluginId">The plugin id.</param>
    /// <param name="version">Optional specific version.</param>
    /// <returns>The result.</returns>
    [McpServerTool(Name = "enable_plugin")]
    [Description("Enable a previously disabled plugin by its id. Takes effect after a server restart.")]
    public WriteResult EnablePlugin(
        [Description("The plugin id (GUID).")] string pluginId,
        [Description("Optional specific version; omit to target the installed version.")] string? version = null)
    {
        McpToolGuard.RequireWriteTools();

        var plugin = ResolvePlugin(pluginId, version);
        _pluginManager.EnablePlugin(plugin);
        return new WriteResult(true, $"Enabled '{plugin.Name}'. Restart the server to apply.");
    }

    private static PackageSummary ToPackageSummary(PackageInfo package)
    {
        var latest = package.Versions.Count > 0 ? package.Versions[0].VersionNumber.ToString() : null;
        return new PackageSummary(
            package.Id.ToString("N"),
            package.Name,
            package.Category,
            package.Owner,
            package.Overview,
            latest);
    }

    private LocalPlugin ResolvePlugin(string pluginId, string? version)
    {
        var id = ToolHelpers.ParseGuid(pluginId, nameof(pluginId));
        var plugin = version is not null
            ? _pluginManager.GetPlugin(id, Version.Parse(version))
            : _pluginManager.Plugins.FirstOrDefault(p => p.Id == id);

        return plugin ?? throw new ArgumentException($"No installed plugin found with id {pluginId}.", nameof(pluginId));
    }
}
