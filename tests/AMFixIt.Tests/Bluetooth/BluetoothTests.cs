using AMFixIt.Core.Bluetooth;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Internet;
using AMFixIt.Core.Sound;
using AMFixIt.Core.Support;
using AMFixIt.Tests.Sound;
using AMFixIt.Tests.Support;

namespace AMFixIt.Tests.Bluetooth;

internal sealed class FakeBluetooth(BluetoothState state) : IBluetoothSystem
{
    public BluetoothState State { get; set; } = state;

    public List<bool> Switched { get; } = [];

    public Task<BluetoothState> ReadAsync(CancellationToken stop = default) => Task.FromResult(State);

    public Task<bool> SetRadioAsync(bool on)
    {
        Switched.Add(on);
        return Task.FromResult(true);
    }
}

public class BluetoothTests
{
    private static readonly BluetoothAdapter Adapter = new(@"USB\VID_8087&PID_0026\5&1", "Intel(R) Wireless Bluetooth(R)", 0);

    private static BluetoothState Working(params PairedDevice[] paired) => new([Adapter], paired) { Radio = RadioState.On, Service = ServiceState.Running };

    [Fact]
    public void A_connected_device_is_fine()
    {
        var found = BluetoothChecker.Check(Working(new PairedDevice("Headphones", true)));

        Assert.All(found, f => Assert.Equal(CheckState.Fine, f.State));
        Assert.Contains("Headphones", found[^1].Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void No_bluetooth_at_all_suggests_an_adapter()
    {
        var found = BluetoothChecker.Check(new BluetoothState([], []));

        Assert.Equal(CheckState.Problem, Assert.Single(found).State);
        Assert.Contains("USB Bluetooth adapter", found[0].HandOff, StringComparison.Ordinal);
    }

    [Fact]
    public void A_switched_off_adapter_is_switched_on_with_permission()
    {
        var found = BluetoothChecker.Check(new BluetoothState([Adapter with { ProblemCode = 22 }], []));

        var fix = Assert.Single(found).Fix;
        Assert.Equal(FixKind.SwitchOnDevice, fix?.Kind);
        Assert.Equal(Adapter.InstanceId, fix?.Target);
        Assert.True(fix?.NeedsPermission);
    }

    [Fact]
    public void A_driver_problem_is_handed_off()
    {
        var found = BluetoothChecker.Check(new BluetoothState([Adapter with { ProblemCode = 43 }], []));

        Assert.Null(Assert.Single(found).Fix);
        Assert.Contains("AM Update", found[0].HandOff, StringComparison.Ordinal);
    }

    [Fact]
    public void Bluetooth_switched_off_is_switched_on_without_permission()
    {
        var found = BluetoothChecker.Check(Working() with { Radio = RadioState.Off });

        var radio = found.Single(f => f.Id == BluetoothChecker.RadioId);
        Assert.Equal(FixKind.TurnOnBluetooth, radio.Fix?.Kind);
        Assert.False(radio.Fix?.NeedsPermission);
        Assert.DoesNotContain(found, f => f.Id == BluetoothChecker.DevicesId);
    }

    [Fact]
    public void A_stopped_service_is_restarted_with_permission()
    {
        var found = BluetoothChecker.Check(Working() with { Service = ServiceState.Stopped });

        Assert.Equal(FixKind.RestartBluetoothService, found[^1].Fix?.Kind);
        Assert.True(found[^1].Fix?.NeedsPermission);
    }

    [Fact]
    public void Paired_but_not_connected_is_only_worth_a_look()
    {
        var found = BluetoothChecker.Check(Working(new PairedDevice("Mouse", false)));

        Assert.Equal(CheckState.WorthALook, found[^1].State);
        Assert.Contains("pair it again", found[^1].HandOff, StringComparison.Ordinal);
    }

    [Fact]
    public void Nothing_paired_explains_pairing_mode()
    {
        var found = BluetoothChecker.Check(Working());

        Assert.Contains("pairing mode", found[^1].HandOff, StringComparison.Ordinal);
    }

    [Fact]
    public void Several_connected_devices_are_listed()
    {
        Assert.Equal("Mouse, Keyboard and Speaker are connected.", BluetoothText.Connected(["Mouse", "Keyboard", "Speaker"]));
    }

    [Fact]
    public async Task Switching_bluetooth_on_can_be_undone()
    {
        var system = new FakeBluetooth(Working() with { Radio = RadioState.Off });
        var problem = new BluetoothProblem(system, new FakePermission(), new MemoryLog());
        await problem.CheckAsync();

        var result = await problem.ApplyAsync(new FixOffer(FixKind.TurnOnBluetooth, null, "", ""));
        Assert.Equal(FixOutcome.Done, result.Outcome);
        Assert.True(problem.Owns(result.Undo!));
        Assert.True(await problem.UndoAsync(result.Undo!));

        Assert.Equal([true, false], system.Switched);
    }

    [Fact]
    public async Task Fixes_with_permission_go_to_the_helper_and_test_mode_changes_nothing()
    {
        var permission = new FakePermission();
        var system = new FakeBluetooth(Working());
        var problem = new BluetoothProblem(system, permission, new MemoryLog());
        var dry = new BluetoothProblem(system, permission, new MemoryLog(), dryRun: true);

        await problem.ApplyAsync(new FixOffer(FixKind.RestartBluetoothService, null, "", "", NeedsPermission: true));
        var nothing = await dry.ApplyAsync(new FixOffer(FixKind.TurnOnBluetooth, null, "", ""));

        Assert.Equal(FixKind.RestartBluetoothService, Assert.Single(permission.Asked).Kind);
        Assert.Equal(FixOutcome.DryRun, nothing.Outcome);
        Assert.Empty(system.Switched);
    }

    [Fact]
    public void The_support_file_hides_device_names()
    {
        var file = SupportFile.ForBluetooth(Working(new PairedDevice("Sam's Galaxy Buds", true)), "0.6.0", "Windows 11", DateTimeOffset.UnixEpoch).Write();

        Assert.DoesNotContain("Sam", file, StringComparison.Ordinal);
        Assert.Contains("Bluetooth device 1", file, StringComparison.Ordinal);
    }
}
