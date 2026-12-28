using AMFixIt.Core.Bluetooth;
using AMFixIt.Core.Camera;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Internet;
using AMFixIt.Core.Microphone;
using AMFixIt.Core.Sound;
using AMFixIt.Core.Support;
using AMFixIt.Windows.Bluetooth;
using AMFixIt.Windows.Fixing;
using AMFixIt.Windows.Internet;
using AMFixIt.Windows.Microphone;
using AMFixIt.Windows.Privacy;
using AMFixIt.Windows.Sound;
using Microsoft.Win32;
using Xunit.Abstractions;

namespace AMFixIt.UI.Tests;

/// <summary>
/// The microphone, Bluetooth and Wi-Fi watch on the real Windows of the build machine, which has no microphone or
/// Bluetooth. Only runs when AMFIXIT_REAL is set, as for <see cref="RealCameraTests"/>.
/// </summary>
public class RealDeviceTests(ITestOutputHelper output)
{
    private static readonly string? Setting = Environment.GetEnvironmentVariable("AMFIXIT_REAL");

    private static string? Exe => Setting is { Length: > 0 } exe && exe != "read" ? exe : null;

    private static WindowsPrivacySwitches MicPrivacy(MemoryLog log) => new(WindowsPrivacySwitches.Microphone, WindowsPrivacySwitches.MicrophonePolicy, log);

    [Fact]
    public async Task Windows_answers_about_microphones()
    {
        if (string.IsNullOrEmpty(Setting))
        {
            return;
        }

        var log = new MemoryLog();
        var state = await new WindowsMicSystem(new WindowsSoundSystem(log), MicPrivacy(log), log).ReadAsync();

        output.WriteLine(SupportFile.ForMicrophone(state, "test", Environment.OSVersion.VersionString, DateTimeOffset.Now).Write());
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));
        Assert.All(MicChecker.Check(state), f => output.WriteLine($"{f.Id}: {f.State}. {f.Detail}"));
        Assert.False(state.InputsUnknown, "Windows didn't list its microphones.");
        Assert.NotEqual(ServiceState.Unknown, state.Service);
    }

    [Fact]
    public async Task Windows_answers_about_bluetooth()
    {
        if (string.IsNullOrEmpty(Setting))
        {
            return;
        }

        var log = new MemoryLog();
        var state = await new WindowsBluetoothSystem(log).ReadAsync();

        output.WriteLine(SupportFile.ForBluetooth(state, "test", Environment.OSVersion.VersionString, DateTimeOffset.Now).Write());
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));
        Assert.All(BluetoothChecker.Check(state), f => output.WriteLine($"{f.Id}: {f.State}. {f.Detail}"));
        Assert.False(state.AdaptersUnknown, "Device Manager didn't answer.");
    }

    [Fact]
    public async Task The_wifi_watch_takes_a_look()
    {
        if (string.IsNullOrEmpty(Setting))
        {
            return;
        }

        var watch = new WifiWatch();
        watch.Add(WatchSample.From(await new WindowsNetSystem(new MemoryLog()).ReadAsync(), DateTimeOffset.Now));

        output.WriteLine(watch.Summary());
        Assert.Equal(WatchResult.Works, watch.Samples[0].Result);
    }

    [Fact]
    public void The_person_s_microphone_switches_go_off_and_on()
    {
        if (Exe is null)
        {
            return;
        }

        var log = new MemoryLog();
        var privacy = MicPrivacy(log);
        try
        {
            Assert.True(privacy.SetForDesktopApps(false));
            Assert.Equal(Access.Denied, privacy.Read().ForDesktopApps);
            Assert.True(privacy.SetForDesktopApps(true));
            Assert.Equal(Access.Allowed, privacy.Read().ForDesktopApps);
            Assert.False(privacy.SetForApp(@"..\NonPackaged", true));
        }
        finally
        {
            privacy.SetForDesktopApps(true);
            output.WriteLine(string.Join(Environment.NewLine, log.Lines));
        }
    }

    [Fact]
    public async Task Microphone_access_for_the_pc_is_switched_on_with_permission()
    {
        if (Exe is not { } exe)
        {
            return;
        }

        using (var key = Registry.LocalMachine.CreateSubKey(WindowsPrivacySwitches.KeyFor(WindowsPrivacySwitches.Microphone)))
        {
            key.SetValue("Value", "Deny");
        }

        var log = new MemoryLog();
        Assert.Equal(Access.Denied, MicPrivacy(log).Read().ForPc);

        var outcome = await new PermissionHelper(exe, log).RunAsync(new PermissionRequest(FixKind.AllowMicrophoneForPc, null));
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));

        Assert.Equal(FixOutcome.Done, outcome);
        Assert.Equal(Access.Allowed, MicPrivacy(log).Read().ForPc);
    }

    [Fact]
    public async Task The_bluetooth_service_is_restarted_with_permission()
    {
        if (Exe is not { } exe)
        {
            return;
        }

        var log = new MemoryLog();
        var outcome = await new PermissionHelper(exe, log).RunAsync(new PermissionRequest(FixKind.RestartBluetoothService, null));
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));

        // The build machine may have no Bluetooth service at all. Then it must say it failed, not pretend.
        using var service = System.ServiceProcess.ServiceController.GetServices().FirstOrDefault(s => s.ServiceName == WindowsBluetoothSystem.Service);
        Assert.Equal(service is null ? FixOutcome.Failed : FixOutcome.Done, outcome);
    }
}
