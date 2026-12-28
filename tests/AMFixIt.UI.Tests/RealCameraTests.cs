using AMFixIt.Core.Camera;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Support;
using AMFixIt.Windows.Camera;
using AMFixIt.Windows.Fixing;
using Microsoft.Win32;
using Xunit.Abstractions;

namespace AMFixIt.UI.Tests;

/// <summary>
/// Talks to the real Windows on the build machine, which has no camera. Only runs when AMFIXIT_REAL is set: to "read"
/// to only read, or to the path of a published AMFixIt.exe to also switch the camera privacy switches off on purpose and
/// back on, the PC-wide one through the part with permission.
/// </summary>
public class RealCameraTests(ITestOutputHelper output)
{
    private static readonly string? Setting = Environment.GetEnvironmentVariable("AMFIXIT_REAL");

    private static string? Exe => Setting is { Length: > 0 } exe && exe != "read" ? exe : null;

    [Fact]
    public async Task Windows_answers_about_cameras()
    {
        if (string.IsNullOrEmpty(Setting))
        {
            return;
        }

        var log = new MemoryLog();
        var state = await new WindowsCameraSystem(log).ReadAsync();

        output.WriteLine(SupportFile.ForCamera(state, "test", Environment.OSVersion.VersionString, DateTimeOffset.Now).Write());
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));
        Assert.All(CameraChecker.Check(state), f => output.WriteLine($"{f.Id}: {f.State}. {f.Detail}"));
        Assert.False(state.DevicesUnknown, "Device Manager didn't answer.");
    }

    [Fact]
    public async Task The_person_s_switches_go_off_and_on()
    {
        if (Exe is null)
        {
            return;
        }

        var log = new MemoryLog();
        var camera = new WindowsCameraSystem(log);
        try
        {
            Assert.True(camera.SetForDesktopApps(false));
            Assert.Equal(Access.Denied, (await camera.ReadAsync()).ForDesktopApps);
            Assert.True(camera.SetForDesktopApps(true));
            Assert.Equal(Access.Allowed, (await camera.ReadAsync()).ForDesktopApps);
        }
        finally
        {
            camera.SetForDesktopApps(true);
            output.WriteLine(string.Join(Environment.NewLine, log.Lines));
        }
    }

    [Fact]
    public async Task Camera_access_for_the_pc_is_switched_on_with_permission()
    {
        if (Exe is not { } exe)
        {
            return;
        }

        using (var key = Registry.LocalMachine.CreateSubKey(WindowsCameraSystem.ConsentKey))
        {
            key.SetValue("Value", "Deny");
        }

        var log = new MemoryLog();
        var camera = new WindowsCameraSystem(log);
        Assert.Equal(Access.Denied, (await camera.ReadAsync()).ForPc);

        var outcome = await new PermissionHelper(exe, log).RunAsync(new PermissionRequest(FixKind.AllowCameraForPc, null));
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));

        Assert.Equal(FixOutcome.Done, outcome);
        Assert.Equal(Access.Allowed, (await camera.ReadAsync()).ForPc);
    }

    [Fact]
    public async Task An_app_windows_does_not_list_is_refused()
    {
        if (Exe is null)
        {
            return;
        }

        Assert.False(new WindowsCameraSystem(new MemoryLog()).SetForApp(@"..\NonPackaged", true));
        Assert.False(new WindowsCameraSystem(new MemoryLog()).SetForApp("Not.An.App_0000", true));
        await Task.CompletedTask;
    }
}
