# Jellyfin MCP Server Plugin

A Jellyfin plugin that hosts a [Model Context Protocol](https://modelcontextprotocol.io) (MCP) server at `/mcp` on the main Jellyfin web server process, built with the official [C# MCP SDK](https://github.com/modelcontextprotocol/csharp-sdk).
MCP-capable AI assistants can connect to your Jellyfin server and query the library, look up items, and inspect server state.

**Access is administrator-only.**
Every request to `/mcp` must carry a valid administrator credential, enforced with Jellyfin's `RequiresElevation` authorization policy.

## How It Works

- The MCP server is registered into Jellyfin's dependency-injection container in `PluginServiceRegistrator` (`AddMcpServer().WithTools<…>()`).
- A standard Jellyfin API controller (`McpController`, route `/mcp`) exposes the [Streamable HTTP transport](https://modelcontextprotocol.io/specification/2025-03-26/basic/transports).
  It is annotated `[Authorize(Policy = Policies.RequiresElevation)]`, so it reuses Jellyfin's own authentication (API keys and admin sessions) without the plugin having to touch the host's ASP.NET Core pipeline.
- The endpoint runs in **stateless mode**: each request builds a short-lived `StreamableHttpServerTransport` bound to the request's `IServiceProvider`, so MCP tools resolve Jellyfin services (`ILibraryManager`, `IUserManager`, `ISessionManager`, `IServerApplicationHost`) from the same container.

## Pagination

Every tool that can return many rows is paginated with a uniform offset-based convention.
Such tools accept `startIndex` (default 0) and `limit` (default = **Default page size**, hard-capped at **Maximum page size**) and return a page object:

```jsonc
{
  "items": [ /* ... */ ],
  "startIndex": 0,
  "limit": 50,
  "totalRecordCount": 1234,
  "returned": 50,
  "hasMore": true
}
```

To page, call again with `startIndex = startIndex + returned` until `hasMore` is `false`.
The maximum page size bounds the size of any single response, so a tool can never return an unbounded set.

## Tools

Tool groups are toggled independently on the plugin configuration page.
Tools are always registered; a disabled group's tools return a clear "disabled" error when called, so toggles take effect without a restart.
📄 marks paginated tools.

**Library tools** - `EnableLibraryTools` (read-only)

| Tool | Description |
| --- | --- |
| `list_libraries` | Configured libraries (virtual folders) with id, collection type, and locations. |
| `query_items` 📄 | Query by name/type/ancestor/genre/year/studio/person/played/favorite, with sorting. |
| `browse_children` 📄 | List the direct children of a container (library, series, season, box set). |
| `get_item` | Item details: genres, tags, people, path, bit rate, provider ids; pass `userId` for played/favorite/resume state. |
| `get_item_images` | Artwork attached to an item (type, path, dimensions). |
| `get_media_sources` | Playable sources: container, size, bit rate, and streams. |
| `get_item_counts` | Aggregate counts by type (movies, series, episodes, albums, songs, artists, box sets). |
| `list_genres` 📄 | Genres with item counts. |
| `list_studios` 📄 | Studios with item counts. |
| `list_people` 📄 | People (actors, directors, writers). |
| `get_latest_items` 📄 | Recently added items for a user. |
| `get_resume_items` 📄 | A user's continue-watching items. |
| `get_next_up` 📄 | Next episode to watch for a user's in-progress shows. |
| `get_similar_items` | Ranked top-N similar items (capped by `limit`, not offset-paginated). |
| `list_playlists` 📄 | A user's playlists with item counts. |
| `get_playlist_items` 📄 | A playlist's entries, including the `playlistItemId` needed for removal. |

**Server tools** - `EnableServerTools` (read-only)

| Tool | Description |
| --- | --- |
| `get_server_info` | Friendly name, version, and system id. |
| `get_server_status` | Combined snapshot in one call: info + active sessions + task states + recent activity (each section toggleable). |
| `list_users` 📄 | User accounts, admin flag, and recent activity. |
| `list_active_sessions` 📄 | Active sessions, client/device, and now-playing item. |
| `list_scheduled_tasks` 📄 | Scheduled tasks with state and progress. |
| `get_task_status` | State and last-run result of a single task. |
| `get_activity_log` 📄 | Server activity log, newest first. |
| `list_plugins` 📄 | Installed plugins with version and status. |
| `list_devices` 📄 | Known client devices with app and last activity. |
| `list_repositories` | Configured plugin repositories (name, URL, enabled). |
| `search_packages` 📄 | Plugin packages available from the configured repositories. |

**Write tools** - `EnableWriteTools` (state-changing)

| Tool | Description |
| --- | --- |
| `mark_played` / `mark_unplayed` | Set a user's played state for an item. |
| `set_favorite` | Set or clear a user's favorite flag for an item. |
| `set_playback_position` | Set a user's saved resume position (ticks). |
| `create_playlist` / `delete_playlist` | Create or delete a playlist. |
| `modify_playlist` | Add and/or remove playlist items in one call. |
| `send_playstate_command` | Stop/Pause/Unpause/NextTrack/PreviousTrack/Seek/Rewind/FastForward a session. |
| `send_message_to_session` | Display a message on a session's client. |
| `play_item_on_session` | Start playback of an item on a session (casting). |
| `send_general_command` | Send a general remote-control command (navigation, volume, mute, OSD, fullscreen, …) to a session. |
| `set_session_volume` | Set a session's absolute output volume (0-100). |
| `set_audio_stream_index` | Select the active audio stream on a session. |
| `set_subtitle_stream_index` | Select the active subtitle stream on a session (-1 to disable). |
| `display_content_on_session` | Navigate a session's client UI to an item's detail page (without playing). |
| `trigger_library_scan` | Queue a scan of all libraries. |
| `scan_library` | Scan a single library for new/changed media. |
| `run_scheduled_task` | Run a scheduled task immediately by id. |
| `refresh_item_metadata` | Queue a metadata refresh for a single item. |
| `add_repository` / `remove_repository` | Add or remove a plugin repository. |
| `install_plugin` | Install a plugin by name from the configured repositories. |
| `uninstall_plugin` | Uninstall an installed plugin. |
| `enable_plugin` / `disable_plugin` | Enable or deactivate an installed plugin. |

Write tools act on behalf of an explicit `userId` where user-specific (the API token is an administrator, not a particular user).
An MCP client with write access has a much larger blast radius than read-only access, so disable this group if you only need read access.
Plugin installs, repository changes, and enable/disable typically require a server restart to take effect.

## Connecting a Client

1. Create an API key under **Dashboard → API Keys**.
   (Server API keys are treated as administrator-level, which the `/mcp` endpoint requires.)
2. Point your MCP client at `http://<your-server>:8096/mcp` (adjust host/port/base-path to match your install).
3. Authenticate.
   Jellyfin uses its own token scheme, **not** an OAuth `Authorization: Bearer` header.
   Supply the API key in whichever of these your MCP client supports:
   - a header `Authorization: MediaBrowser Token="<api-key>"`, or
   - a query parameter on the URL: `http://<your-server>:8096/mcp?api_key=<api-key>`.

   If your client only offers a plain "Bearer token" field, it will **not** work as a bearer header, so use the `?api_key=` URL form (or a client that allows custom headers) instead.

## Installation

Add the repository manifest URL in **Dashboard → Plugins → Repositories**, then install "MCP Server" from the catalog and restart Jellyfin.

```
Stable:   https://raw.githubusercontent.com/Shadowghost/jellyfin-plugin-mcp/metadata/stable/manifest.json
Unstable: https://raw.githubusercontent.com/Shadowghost/jellyfin-plugin-mcp/metadata/unstable/manifest.json
```

### Manual installation

```bash
dotnet build jellyfin-plugin-mcp.slnx -c Release
```

Copy `Jellyfin.Plugin.Mcp/bin/Release/net10.0/Jellyfin.Plugin.Mcp.dll` (along with the `ModelContextProtocol*.dll` dependencies) to `<jellyfin-data>/plugins/MCP Server_1.0.0.0/` with a `meta.json`, and restart Jellyfin.

## Configuration

Access from **Dashboard → Plugins → MCP Server**.

- **Expose library tools** / **Expose server tools** - toggle the read-only tool groups.
- **Expose write tools** - toggle the state-changing tools.
- **Default page size** - page size used when a tool call does not request one.
- **Maximum page size** - hard ceiling on items returned by any single tool call.

Changes saved here take effect immediately; the plugin reads the live configuration on each tool call, so no restart is needed to flip a group on or off.

## Requirements

- Jellyfin 12+ (plugin ABI `12.0.0.0`)
- .NET 10

## Building

Building requires the Jellyfin NuGet packages, which are served from the Jellyfin GitHub Packages feed.
CI authenticates with the `JELLYFIN_NUGET_TOKEN` secret (exposed as `NUGET_AUTH_TOKEN`); see `nuget.config`.
To build against a local Jellyfin source checkout instead, use `build-local.sh`.
