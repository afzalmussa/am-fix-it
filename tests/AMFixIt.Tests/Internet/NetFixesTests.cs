using AMFixIt.Core.Fixing;
using AMFixIt.Core.Internet;
using AMFixIt.Tests.Sound;
using AMFixIt.Tests.Support;

namespace AMFixIt.Tests.Internet;

internal sealed class FakeNet(NetState state) : INetSystem
{
    public NetState State { get; set; } = state;

    public List<string> Calls { get; } = [];

    public bool Works { get; set; } = true;

    public Task<NetState> ReadAsync(CancellationToken stop = default) => Task.FromResult(State);

    public Task<bool> SetWifiAsync(bool on) => Task.FromResult(Did($"wifi {on}"));

    public bool ForgetSavedAddresses() => Did("forget");

    public bool SetProxy(bool on) => Did($"proxy {on}");

    private bool Did(string call)
    {
        Calls.Add(call);
        return Works;
    }
}

public class NetFixesTests
{
    private static (NetFixes Fixes, FakeNet Net, FakePermission Permission) Make(bool dryRun = false)
    {
        var net = new FakeNet(new NetState([]));
        var helper = new FakePermission();
        return (new NetFixes(net, helper, new MemoryLog(), dryRun: dryRun), net, helper);
    }

    [Theory]
    [InlineData(FixKind.TurnOnWifi, "wifi True", "wifi False")]
    [InlineData(FixKind.TurnOffProxy, "proxy False", "proxy True")]
    public async Task Fixes_that_change_a_setting_can_be_undone(FixKind kind, string change, string undo)
    {
        var (fixes, net, _) = Make();

        var result = await fixes.ApplyAsync(new FixOffer(kind, null, "", ""));

        Assert.Equal(FixOutcome.Done, result.Outcome);
        Assert.Equal([change], net.Calls);
        Assert.NotNull(result.Undo);
        Assert.True(await fixes.UndoAsync(result.Undo));
        Assert.Equal(undo, net.Calls[^1]);
    }

    [Fact]
    public async Task Forgetting_saved_addresses_has_nothing_to_undo()
    {
        var (fixes, net, _) = Make();

        var result = await fixes.ApplyAsync(new FixOffer(FixKind.ForgetSavedAddresses, null, "", ""));

        Assert.Equal(FixOutcome.Done, result.Outcome);
        Assert.Null(result.Undo);
        Assert.Equal(["forget"], net.Calls);
    }

    [Fact]
    public async Task A_change_windows_refuses_fails()
    {
        var (fixes, net, _) = Make();
        net.Works = false;

        Assert.Equal(FixOutcome.Failed, (await fixes.ApplyAsync(new FixOffer(FixKind.TurnOnWifi, null, "", ""))).Outcome);
    }

    [Theory]
    [InlineData(FixKind.RenewAddress, "{wifi}")]
    [InlineData(FixKind.RestartWifiService, null)]
    [InlineData(FixKind.SwitchOnDevice, @"PCI\WIFI")]
    public async Task Fixes_with_permission_go_to_the_helper(FixKind kind, string? target)
    {
        var (fixes, net, helper) = Make();

        await fixes.ApplyAsync(new FixOffer(kind, target, "", "", NeedsPermission: true));

        Assert.Equal(new PermissionRequest(kind, target), helper.Asked.Single());
        Assert.Empty(net.Calls);
        Assert.True(PermissionRules.IsAllowed(kind));
    }

    [Fact]
    public async Task Test_mode_changes_nothing()
    {
        var (fixes, net, helper) = Make(dryRun: true);

        Assert.Equal(FixOutcome.DryRun, (await fixes.ApplyAsync(new FixOffer(FixKind.TurnOffProxy, null, "", ""))).Outcome);
        Assert.Empty(net.Calls);
        Assert.Empty(helper.Asked);
    }

    [Fact]
    public async Task The_problem_owns_its_undo_and_saves_a_support_file_with_no_network_names()
    {
        var net = new FakeNet(new NetState([new NetAdapter("{wifi}", "PCI", "Intel Wi-Fi", AdapterKind.WiFi)]) { WifiRadio = RadioState.Off });
        var problem = new NetProblem(net, new NetFixes(net, new FakePermission(), new MemoryLog()), new MemoryLog());

        await problem.CheckAsync();
        var json = problem.SupportDetails("0.3.0", "Windows 11", DateTimeOffset.UnixEpoch);

        Assert.True(problem.Owns(new UndoStep(FixKind.TurnOnWifi, "wifi", "", DateTimeOffset.UnixEpoch)));
        Assert.False(problem.Owns(new UndoStep(FixKind.ChoosePrinter, "x", "", DateTimeOffset.UnixEpoch)));
        Assert.Contains("\"problem\": \"internet\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("ssid", json, StringComparison.OrdinalIgnoreCase);
    }
}
