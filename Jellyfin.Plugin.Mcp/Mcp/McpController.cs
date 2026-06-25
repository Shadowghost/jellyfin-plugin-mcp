using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using MediaBrowser.Common.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Jellyfin.Plugin.Mcp.Mcp;

/// <summary>
/// Hosts the Model Context Protocol (MCP) Streamable HTTP endpoint at <c>/mcp</c> on the main
/// Jellyfin web server. The endpoint is admin-only: every request must carry a valid
/// administrator API token or session, enforced by <see cref="Policies.RequiresElevation"/>.
/// </summary>
/// <remarks>
/// The endpoint is driven in stateless mode: each request constructs a short-lived
/// <see cref="StreamableHttpServerTransport"/> bound to the request's
/// <see cref="System.IServiceProvider"/> so MCP tools resolve Jellyfin services from the same
/// DI container. This avoids taking over Jellyfin's ASP.NET Core routing/auth pipeline, which a
/// plugin cannot configure directly.
/// </remarks>
[ApiController]
[Authorize(Policy = Policies.RequiresElevation)]
[Route("mcp")]
public class McpController : ControllerBase
{
    private readonly ILoggerFactory _loggerFactory;
    private readonly IOptionsFactory<McpServerOptions> _optionsFactory;
    private readonly ILogger<McpController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="McpController"/> class.
    /// </summary>
    /// <param name="loggerFactory">The logger factory used by the MCP server and transport.</param>
    /// <param name="optionsFactory">Factory for fresh per-request <see cref="McpServerOptions"/>.</param>
    /// <param name="logger">The controller logger.</param>
    public McpController(
        ILoggerFactory loggerFactory,
        IOptionsFactory<McpServerOptions> optionsFactory,
        ILogger<McpController> logger)
    {
        _loggerFactory = loggerFactory;
        _optionsFactory = optionsFactory;
        _logger = logger;
    }

    /// <summary>
    /// Handles a JSON-RPC message sent by an MCP client. Responses are streamed back as
    /// Server-Sent Events; notifications and responses that produce no reply yield 202 Accepted.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [HttpPost]
    public async Task HandlePostAsync()
    {
        var accept = Request.GetTypedHeaders().Accept;
        if (!accept.Any(h => MatchesMediaType(h.MediaType.Value, "application/json"))
            || !accept.Any(h => MatchesMediaType(h.MediaType.Value, "text/event-stream")))
        {
            await WriteJsonRpcErrorAsync(
                StatusCodes.Status406NotAcceptable,
                "Not Acceptable: Client must accept both application/json and text/event-stream.").ConfigureAwait(false);
            return;
        }

        JsonRpcMessage? message;
        try
        {
            message = await Request.ReadFromJsonAsync<JsonRpcMessage>(McpJsonUtilities.DefaultOptions, HttpContext.RequestAborted).ConfigureAwait(false);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Rejected MCP request with malformed JSON-RPC body");
            message = null;
        }

        if (message is null)
        {
            await WriteJsonRpcErrorAsync(
                StatusCodes.Status400BadRequest,
                "Bad Request: The POST body did not contain a valid JSON-RPC message.").ConfigureAwait(false);
            return;
        }

        var options = _optionsFactory.Create(Options.DefaultName);

        // The request scope is already a DI scope, so let the server reuse it rather than nest one.
        options.ScopeRequests = false;

        var transport = new StreamableHttpServerTransport(_loggerFactory)
        {
            Stateless = true,
        };

        McpServer? server = null;
        try
        {
            server = McpServer.Create(transport, options, _loggerFactory, HttpContext.RequestServices);
            var runTask = server.RunAsync(HttpContext.RequestAborted);

            Response.Headers.ContentType = "text/event-stream";
            Response.Headers.CacheControl = "no-cache,no-store";

            var wroteResponse = await transport.HandlePostRequestAsync(message, Response.Body, HttpContext.RequestAborted).ConfigureAwait(false);
            if (!wroteResponse)
            {
                Response.Headers.ContentType = (string?)null;
                Response.StatusCode = StatusCodes.Status202Accepted;
            }

            // Disposing the transport completes its incoming channel, which lets the server's
            // session loop (runTask) finish. Await it so session-loop faults surface here.
            await transport.DisposeAsync().ConfigureAwait(false);
            await runTask.ConfigureAwait(false);
        }
        finally
        {
            // DisposeAsync is idempotent; this covers the early-throw paths.
            await transport.DisposeAsync().ConfigureAwait(false);
            if (server is not null)
            {
                await server.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Server-initiated SSE streams are not offered in stateless mode.
    /// </summary>
    /// <returns>An <see cref="IActionResult"/> indicating the method is not allowed.</returns>
    [HttpGet]
    public IActionResult HandleGet()
    {
        Response.Headers.Allow = "POST";
        return StatusCode(StatusCodes.Status405MethodNotAllowed);
    }

    /// <summary>
    /// There are no persistent sessions to terminate in stateless mode.
    /// </summary>
    /// <returns>An <see cref="IActionResult"/> indicating the method is not allowed.</returns>
    [HttpDelete]
    public IActionResult HandleDelete()
    {
        Response.Headers.Allow = "POST";
        return StatusCode(StatusCodes.Status405MethodNotAllowed);
    }

    private static bool MatchesMediaType(string? mediaType, string expected)
        => mediaType is not null
           && (mediaType.Equals(expected, System.StringComparison.OrdinalIgnoreCase)
               || mediaType.Equals("*/*", System.StringComparison.Ordinal)
               || mediaType.Equals(expected.Split('/')[0] + "/*", System.StringComparison.OrdinalIgnoreCase));

    private async Task WriteJsonRpcErrorAsync(int statusCode, string message)
    {
        Response.StatusCode = statusCode;
        Response.Headers.ContentType = "application/json";
        var payload = new
        {
            jsonrpc = "2.0",
            id = (object?)null,
            error = new { code = -32600, message },
        };
        await Response.WriteAsJsonAsync(payload, HttpContext.RequestAborted).ConfigureAwait(false);
    }
}
