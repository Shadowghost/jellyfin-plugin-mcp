using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.Mcp;
using Jellyfin.Plugin.Mcp.Configuration;
using Jellyfin.Plugin.Mcp.Mcp.Tools;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller.Session;
using MediaBrowser.Model.Serialization;
using MediaBrowser.Model.Session;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.Mcp.Tests;

public class SessionControlToolsTests
{
    private static Plugin CreatePlugin(bool enableWriteTools = true)
    {
        var appPaths = Substitute.For<IApplicationPaths>();
        appPaths.PluginConfigurationsPath.Returns(Path.GetTempPath());

        var xmlSerializer = Substitute.For<IXmlSerializer>();
        xmlSerializer
            .DeserializeFromFile(typeof(PluginConfiguration), Arg.Any<string>())
            .Returns(_ => new PluginConfiguration());

        var plugin = new Plugin(appPaths, xmlSerializer);
        plugin.Configuration.EnableWriteTools = enableWriteTools;
        return plugin;
    }

    private static (SessionControlTools Tools, ISessionManager SessionManager) CreateTools(bool enableWriteTools = true)
    {
        CreatePlugin(enableWriteTools);
        var sessionManager = Substitute.For<ISessionManager>();
        sessionManager
            .SendGeneralCommand(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<GeneralCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        return (new SessionControlTools(sessionManager), sessionManager);
    }

    [Fact]
    public async Task SendGeneralCommand_ParsesNameAndForwards()
    {
        var (tools, sessionManager) = CreateTools();
        GeneralCommand? captured = null;
        sessionManager
            .SendGeneralCommand(Arg.Any<string>(), "session-1", Arg.Do<GeneralCommand>(c => captured = c), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var result = await tools.SendGeneralCommand("session-1", "gohome", cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.Success);
        Assert.NotNull(captured);
        Assert.Equal(GeneralCommandType.GoHome, captured!.Name);
    }

    [Fact]
    public async Task SendGeneralCommand_CopiesArguments()
    {
        var (tools, sessionManager) = CreateTools();
        GeneralCommand? captured = null;
        sessionManager
            .SendGeneralCommand(Arg.Any<string>(), Arg.Any<string>(), Arg.Do<GeneralCommand>(c => captured = c), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        await tools.SendGeneralCommand("s", "SetRepeatMode", new() { ["RepeatMode"] = "RepeatAll" }, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(GeneralCommandType.SetRepeatMode, captured!.Name);
        Assert.Equal("RepeatAll", captured.Arguments["RepeatMode"]);
    }

    [Fact]
    public async Task SendGeneralCommand_ThrowsOnUnknownCommand()
    {
        var (tools, _) = CreateTools();
        await Assert.ThrowsAsync<ArgumentException>(() => tools.SendGeneralCommand("s", "NotACommand", cancellationToken: TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SetSessionVolume_SendsSetVolumeWithArgument()
    {
        var (tools, sessionManager) = CreateTools();
        GeneralCommand? captured = null;
        sessionManager
            .SendGeneralCommand(Arg.Any<string>(), Arg.Any<string>(), Arg.Do<GeneralCommand>(c => captured = c), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        await tools.SetSessionVolume("s", 42, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(GeneralCommandType.SetVolume, captured!.Name);
        Assert.Equal("42", captured.Arguments["Volume"]);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task SetSessionVolume_RejectsOutOfRange(int volume)
    {
        var (tools, sessionManager) = CreateTools();
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => tools.SetSessionVolume("s", volume, cancellationToken: TestContext.Current.CancellationToken));
        await sessionManager.DidNotReceive().SendGeneralCommand(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<GeneralCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetSubtitleStreamIndex_AllowsDisableValue()
    {
        var (tools, sessionManager) = CreateTools();
        GeneralCommand? captured = null;
        sessionManager
            .SendGeneralCommand(Arg.Any<string>(), Arg.Any<string>(), Arg.Do<GeneralCommand>(c => captured = c), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        await tools.SetSubtitleStreamIndex("s", -1, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(GeneralCommandType.SetSubtitleStreamIndex, captured!.Name);
        Assert.Equal("-1", captured.Arguments["Index"]);
    }

    [Fact]
    public async Task DisplayContentOnSession_RequiresValidItemId()
    {
        var (tools, _) = CreateTools();
        await Assert.ThrowsAsync<ArgumentException>(() => tools.DisplayContentOnSession("s", "not-a-guid", cancellationToken: TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RemoteControlTools_BlockedWhenWriteToolsDisabled()
    {
        var (tools, sessionManager) = CreateTools(enableWriteTools: false);

        await Assert.ThrowsAsync<InvalidOperationException>(() => tools.SendGeneralCommand("s", "GoHome", cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<InvalidOperationException>(() => tools.SetSessionVolume("s", 50, cancellationToken: TestContext.Current.CancellationToken));

        await sessionManager.DidNotReceive().SendGeneralCommand(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<GeneralCommand>(), Arg.Any<CancellationToken>());
    }
}
