using AMFixIt.Core.Fixing;
using AMFixIt.Core.Internet;
using AMFixIt.Core.Logging;
using AMFixIt.ViewModels;

namespace AMFixIt.UI.Tests;

internal sealed class FakeNetSystem(NetState state) : INetSystem
{
    public NetState State { get; set; } = state;

    public List<string> Calls { get; } = [];

    public Task<NetState> ReadAsync(CancellationToken stop = default) => Task.FromResult(State);

    public Task<bool> SetWifiAsync(bool on)
    {
        Calls.Add($"wifi {on}");
        State = State with { WifiRadio = on ? RadioState.On : RadioState.Off };
        return Task.FromResult(true);
    }

    public bool ForgetSavedAddresses()
    {
        Calls.Add("forget");
        return true;
    }

    public bool SetProxy(bool on)
    {
        Calls.Add($"proxy {on}");
        return true;
    }
}

public class NetScreenTests
{
    private static (ProblemViewModel Screen, FakeNetSystem Net, FakeShell Shell) Make(NetState state)
    {
        var net = new FakeNetSystem(state);
        var log = new MemoryLog();
        var last = new LastFix(Path.Combine(Path.GetTempPath(), "amfixit-ui-tests", Guid.NewGuid().ToString("N"), "last-fix.json"), log);
        var shell = new FakeShell();
        var screen = new ProblemViewModel(new NetProblem(net, new NetFixes(net, new FakePermission(), log), log), NetActions.Make(shell), last, new FakeDialogs(), log);
        return (screen, net, shell);
    }

    [Fact]
    public async Task Wifi_switched_off_is_switched_on_and_can_be_undone()
    {
        var (screen, net, _) = Make(new NetState([new NetAdapter("{w}", "PCI", "Intel Wi-Fi", AdapterKind.WiFi)])
        {
            WifiRadio = RadioState.Off,
            WifiService = AMFixIt.Core.Sound.ServiceState.Running,
        });
        await screen.LoadAsync();

        await screen.Findings.Single(f => f.HasFix).FixCommand.ExecuteAsync(null);

        Assert.Equal(["wifi True"], net.Calls);

        // Wi-Fi is now on but not joined, so the same line still needs attention: it mustn't claim it's fixed.
        Assert.StartsWith(FixText.NotFixed(NetText.WifiTitle), screen.NewsText);
        Assert.True(screen.CanUndo);

        await screen.UndoCommand.ExecuteAsync(null);
        Assert.Equal("wifi False", net.Calls[^1]);
    }

    [Fact]
    public async Task The_buttons_open_the_wifi_list_and_the_sign_in_page()
    {
        var (screen, _, shell) = Make(new NetState([]));
        await screen.LoadAsync();

        foreach (var action in screen.Actions)
        {
            await action.Run.ExecuteAsync(null);
        }

        Assert.Equal([NetText.ShowNetworksAddress, "sign-in page", NetText.NetworkSettingsAddress], shell.Opened);
    }
}
