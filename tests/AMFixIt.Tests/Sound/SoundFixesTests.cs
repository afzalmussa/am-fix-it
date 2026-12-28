using AMFixIt.Core.Fixing;
using AMFixIt.Core.Sound;
using AMFixIt.Tests.Support;
using Microsoft.Extensions.Time.Testing;

namespace AMFixIt.Tests.Sound;

internal sealed class FakeSound(SoundState state) : ISoundSystem
{
    public SoundState State { get; set; } = state;

    public List<string> Calls { get; } = [];

    public bool Works { get; set; } = true;

    public Task<SoundState> ReadAsync(CancellationToken stop = default) => Task.FromResult(State);

    public bool ChooseOutput(string output) => Did($"choose {output}");

    public bool SetOutputVolume(string output, double? volume, bool? muted) => Did($"volume {output} {volume?.ToString() ?? "-"} {muted?.ToString() ?? "-"}");

    public bool SetAppVolume(string output, string session, double? volume, bool? muted) => Did($"app {output} {session} {volume?.ToString() ?? "-"} {muted?.ToString() ?? "-"}");

    public bool SwitchOutput(string output, bool on) => Did($"switch {output} {on}");

    private bool Did(string call)
    {
        Calls.Add(call);
        return Works;
    }
}

internal sealed class FakePermission(FixOutcome outcome = FixOutcome.Done) : IPermissionHelper
{
    public List<PermissionRequest> Asked { get; } = [];

    public Task<FixOutcome> RunAsync(PermissionRequest request, CancellationToken stop = default)
    {
        Asked.Add(request);
        return Task.FromResult(outcome);
    }
}

public class SoundFixesTests
{
    private static readonly FakeTimeProvider Clock = new(new DateTimeOffset(2026, 12, 28, 11, 0, 0, TimeSpan.Zero));

    private static SoundState Before() => new(
        [
            new SoundOutput("spk", "Speakers", OutputKind.Speakers, OutputState.Active, false) { Volume = 0.01, Muted = true },
            new SoundOutput("tv", "TV", OutputKind.Screen, OutputState.Active, true) { Volume = 1, Muted = false },
            new SoundOutput("off", "Line out", OutputKind.Other, OutputState.SwitchedOff, false),
        ],
        [],
        [new AppSound("s1", "Teams", 0.8, true)],
        ServiceState.Running);

    private static (SoundFixes Fixes, FakeSound Sound, FakePermission Permission) Make(bool dryRun = false, FixOutcome permission = FixOutcome.Done)
    {
        var sound = new FakeSound(Before());
        var helper = new FakePermission(permission);
        return (new SoundFixes(sound, helper, new MemoryLog(), Clock, dryRun), sound, helper);
    }

    [Fact]
    public async Task Choosing_an_output_remembers_the_one_before()
    {
        var (fixes, sound, _) = Make();

        var result = await fixes.ApplyAsync(new FixOffer(FixKind.ChooseOutput, "spk", "Use Speakers", ""), Before());

        Assert.Equal(FixOutcome.Done, result.Outcome);
        Assert.Equal(["choose spk"], sound.Calls);
        Assert.Equal("tv", result.Undo?.PreviousOutput);
        Assert.Equal("Sound was moved from TV to Speakers.", result.Undo?.Description);

        Assert.True(await fixes.UndoAsync(result.Undo!));
        Assert.Equal("choose tv", sound.Calls[^1]);
    }

    [Fact]
    public async Task Turning_up_a_very_quiet_output_goes_to_half_way_and_undo_puts_it_back()
    {
        var (fixes, sound, _) = Make();

        var result = await fixes.ApplyAsync(new FixOffer(FixKind.TurnUpOutput, "spk", "Turn it up", ""), Before());

        Assert.Equal("volume spk 0.5 False", sound.Calls.Single());
        Assert.Equal(0.01, result.Undo?.Volume);
        Assert.True(result.Undo?.Muted);
        Assert.Equal(Clock.GetUtcNow(), result.Undo?.At);

        await fixes.UndoAsync(result.Undo!);
        Assert.Equal("volume spk 0.01 True", sound.Calls[^1]);
    }

    [Fact]
    public async Task A_muted_program_at_a_normal_volume_is_only_unmuted()
    {
        var (fixes, sound, _) = Make();

        var result = await fixes.ApplyAsync(new FixOffer(FixKind.TurnUpApp, "s1", "Turn it up", "") { Output = "tv" }, Before());

        Assert.Equal("app tv s1 - False", sound.Calls.Single());
        Assert.Equal("tv", result.Undo?.Output);
    }

    [Fact]
    public async Task Switching_on_an_output_can_be_undone()
    {
        var (fixes, sound, _) = Make();

        var result = await fixes.ApplyAsync(new FixOffer(FixKind.SwitchOnOutput, "off", "Switch it on", ""), Before());
        await fixes.UndoAsync(result.Undo!);

        Assert.Equal(["switch off True", "switch off False"], sound.Calls);
    }

    [Theory]
    [InlineData(FixOutcome.Done)]
    [InlineData(FixOutcome.PermissionRefused)]
    [InlineData(FixOutcome.LostTouch)]
    public async Task Fixes_that_need_permission_go_to_the_helper_and_cannot_be_undone(FixOutcome outcome)
    {
        var (fixes, sound, helper) = Make(permission: outcome);

        var result = await fixes.ApplyAsync(new FixOffer(FixKind.RestartSoundService, null, "Restart it", "", NeedsPermission: true), Before());

        Assert.Equal(outcome, result.Outcome);
        Assert.Null(result.Undo);
        Assert.Empty(sound.Calls);
        Assert.Equal([new PermissionRequest(FixKind.RestartSoundService, null)], helper.Asked);
    }

    [Fact]
    public async Task Test_mode_changes_nothing()
    {
        var (fixes, sound, helper) = Make(dryRun: true);

        var result = await fixes.ApplyAsync(new FixOffer(FixKind.ChooseOutput, "spk", "", ""), Before());
        var permission = await fixes.ApplyAsync(new FixOffer(FixKind.SwitchOnDevice, "x", "", "", NeedsPermission: true), Before());

        Assert.Equal(FixOutcome.DryRun, result.Outcome);
        Assert.Equal(FixOutcome.DryRun, permission.Outcome);
        Assert.Empty(sound.Calls);
        Assert.Empty(helper.Asked);
    }

    [Fact]
    public async Task Windows_refusing_the_change_is_a_failure_with_nothing_to_undo()
    {
        var (fixes, sound, _) = Make();
        sound.Works = false;

        var result = await fixes.ApplyAsync(new FixOffer(FixKind.TurnUpOutput, "spk", "", ""), Before());

        Assert.Equal(FixOutcome.Failed, result.Outcome);
        Assert.Null(result.Undo);
    }

    [Fact]
    public async Task A_target_the_check_never_saw_is_refused()
    {
        var (fixes, sound, _) = Make();

        var result = await fixes.ApplyAsync(new FixOffer(FixKind.TurnUpOutput, "somewhere-else", "", ""), Before());

        Assert.Equal(FixOutcome.Failed, result.Outcome);
        Assert.Empty(sound.Calls);
    }
}
