using AMFixIt.Core.Fixing;
using AMFixIt.Core.Sound;
using AMFixIt.Core.Support;
using AMFixIt.Windows.Fixing;
using AMFixIt.Windows.Sound;
using Xunit.Abstractions;

namespace AMFixIt.UI.Tests;

/// <summary>
/// Talks to the real Windows on the build machine. Only runs when AMFIXIT_REAL_SOUND is set: to "read" to only read, or
/// to the path of a published AMFixIt.exe to also restart the sound services through the part with permission.
/// </summary>
public class RealSoundTests(ITestOutputHelper output)
{
    private static readonly string? Setting = Environment.GetEnvironmentVariable("AMFIXIT_REAL_SOUND");

    [Fact]
    public async Task Windows_answers_about_sound()
    {
        if (string.IsNullOrEmpty(Setting))
        {
            return;
        }

        var log = new MemoryLog();
        var state = await new WindowsSoundSystem(log).ReadAsync();

        // What a support file would hold, so the machine can be turned into a recorded state if needed.
        output.WriteLine(SupportFile.ForSound(state, "test", Environment.OSVersion.VersionString, DateTimeOffset.Now).Write());
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));
        Assert.False(state.OutputsUnknown, "Windows didn't list its sound outputs.");
        Assert.False(state.CardsUnknown, "Device Manager didn't answer.");
        Assert.All(SoundChecker.Check(state), f => output.WriteLine($"{f.Id}: {f.State}. {f.Detail}"));
    }

    [Fact]
    public async Task The_sound_services_restart_with_permission()
    {
        if (Setting is not { Length: > 0 } exe || exe == "read")
        {
            return;
        }

        var log = new MemoryLog();
        var outcome = await new PermissionHelper(exe, log).RunAsync(new PermissionRequest(FixKind.RestartSoundService, null));
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));

        Assert.Equal(FixOutcome.Done, outcome);
        Assert.Equal(ServiceState.Running, (await new WindowsSoundSystem(log).ReadAsync()).Service);
    }

    [Fact]
    public async Task The_part_with_permission_refuses_a_device_that_is_not_a_sound_device()
    {
        if (Setting is not { Length: > 0 } exe || exe == "read")
        {
            return;
        }

        var log = new MemoryLog();
        var outcome = await new PermissionHelper(exe, log).RunAsync(new PermissionRequest(FixKind.SwitchOnDevice, @"ROOT\NOT-A-DEVICE\0000"));
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));

        Assert.Equal(FixOutcome.Failed, outcome);
        Assert.Contains(log.Lines, l => l.Contains("Refused to switch on", StringComparison.Ordinal));
    }
}
