using AMFixIt.Core.Camera;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Microphone;
using AMFixIt.Core.Privacy;
using AMFixIt.Core.Sound;
using AMFixIt.Core.Support;
using AMFixIt.Tests.Sound;
using AMFixIt.Tests.Support;
using Microsoft.Extensions.Time.Testing;

namespace AMFixIt.Tests.Microphone;

internal sealed class FakePrivacy(PrivacyState state) : IPrivacySwitches
{
    public PrivacyState State { get; set; } = state;

    public List<string> Calls { get; } = [];

    public PrivacyState Read() => State;

    public bool SetForApps(bool allowed) => Did($"apps {allowed}");

    public bool SetForDesktopApps(bool allowed) => Did($"desktop {allowed}");

    public bool SetForApp(string id, bool allowed) => Did($"app {id} {allowed}");

    private bool Did(string call)
    {
        Calls.Add(call);
        return true;
    }
}

internal sealed class FakeMic(MicState state) : IMicSystem
{
    public MicState State { get; set; } = state;

    public Task<MicState> ReadAsync(CancellationToken stop = default) => Task.FromResult(State);
}

public class MicTests
{
    private static readonly FakeTimeProvider Clock = new(new DateTimeOffset(2026, 12, 28, 15, 0, 0, TimeSpan.Zero));

    private static readonly SoundOutput Laptop = new("mic", "Microphone Array", OutputKind.Other, OutputState.Active, true) { Volume = 0.8, Muted = false };

    private static readonly SoundOutput Headset = new("head", "Headset Microphone", OutputKind.Headset, OutputState.Active, false) { Volume = 0.7, Muted = false };

    private static MicState State(params SoundOutput[] inputs) => new(inputs, ServiceState.Running, new PrivacyState());

    [Fact]
    public void A_working_microphone_is_fine_and_mentions_a_mute_key()
    {
        var found = MicChecker.Check(State(Laptop));

        Assert.All(found, f => Assert.Equal(CheckState.Fine, f.State));
        Assert.Contains("mute button", found.Single(f => f.Id == MicChecker.LevelId).HandOff, StringComparison.Ordinal);
    }

    [Fact]
    public void A_stopped_sound_service_is_the_only_finding()
    {
        var found = MicChecker.Check(State(Laptop) with { Service = ServiceState.Stopped });

        Assert.Equal(MicChecker.ServiceId, Assert.Single(found).Id);
        Assert.True(found[0].Fix?.NeedsPermission);
    }

    [Fact]
    public void A_muted_microphone_is_turned_up()
    {
        var found = MicChecker.Check(State(Laptop with { Muted = true }));

        var level = found.Single(f => f.Id == MicChecker.LevelId);
        Assert.Equal(CheckState.Problem, level.State);
        Assert.Equal(FixKind.TurnUpInput, level.Fix?.Kind);
        Assert.Equal("mic", level.Fix?.Target);
    }

    [Fact]
    public void A_connected_headset_is_suggested_over_the_laptop_microphone()
    {
        var found = MicChecker.Check(State(Laptop, Headset));

        var choice = found.Single(f => f.Id == MicChecker.DefaultId);
        Assert.Equal(CheckState.WorthALook, choice.State);
        Assert.Equal(FixKind.ChooseInput, choice.Fix?.Kind);
        Assert.Equal("head", choice.Fix?.Target);
    }

    [Fact]
    public void A_switched_off_microphone_can_be_switched_on_without_permission()
    {
        var found = MicChecker.Check(State(Laptop with { State = OutputState.SwitchedOff, IsDefault = false }));

        var inputs = Assert.Single(found);
        Assert.Equal(FixKind.SwitchOnInput, inputs.Fix?.Kind);
        Assert.False(inputs.Fix?.NeedsPermission);
    }

    [Fact]
    public void No_microphone_hands_off_with_what_to_plug_in()
    {
        var found = MicChecker.Check(State());

        Assert.Equal(CheckState.Problem, Assert.Single(found).State);
        Assert.Contains("headset", found[0].HandOff, StringComparison.Ordinal);
    }

    [Fact]
    public void The_pc_switch_needs_permission_and_hides_the_switches_under_it()
    {
        var found = MicChecker.Check(State(Laptop) with { Privacy = new PrivacyState { ForPc = Access.Denied, ForApps = Access.Denied } });

        Assert.Equal(MicChecker.ForPcId, found[^1].Id);
        Assert.Equal(FixKind.AllowMicrophoneForPc, found[^1].Fix?.Kind);
        Assert.True(found[^1].Fix?.NeedsPermission);
        Assert.DoesNotContain(found, f => f.Id == MicChecker.ForAppsId);
    }

    [Fact]
    public void A_rule_is_handed_off_and_never_changed()
    {
        var found = MicChecker.Check(State(Laptop) with { Privacy = new PrivacyState { BlockedByRule = true, ForPc = Access.Denied } });

        Assert.Equal(MicChecker.RuleId, found[^1].Id);
        Assert.Null(found[^1].Fix);
        Assert.DoesNotContain(found, f => f.Id == MicChecker.ForPcId);
    }

    [Fact]
    public void Apps_switched_off_one_by_one_are_worth_a_look()
    {
        var found = MicChecker.Check(State(Laptop) with { Privacy = new PrivacyState { DeniedApps = [new CameraApp("MSTeams_8wekyb3d8bbwe", "Microsoft Teams")] } });

        var app = found.Single(f => f.Id.StartsWith(MicChecker.AppIdPrefix, StringComparison.Ordinal));
        Assert.Equal(CheckState.WorthALook, app.State);
        Assert.Equal("MSTeams_8wekyb3d8bbwe", app.Fix?.Target);
    }

    [Fact]
    public async Task Fixes_change_the_microphone_and_can_be_undone()
    {
        var before = State(Laptop with { Volume = 0.01, Muted = true }, Headset);
        var sound = new FakeSound(new SoundState([], [], [], ServiceState.Running));
        var privacy = new FakePrivacy(new PrivacyState());
        var fixes = new MicFixes(sound, privacy, new FakePermission(), new MemoryLog(), Clock);

        var turnUp = await fixes.ApplyAsync(new FixOffer(FixKind.TurnUpInput, "mic", "", ""), before);
        var choose = await fixes.ApplyAsync(new FixOffer(FixKind.ChooseInput, "head", "", ""), before);
        Assert.Equal(FixOutcome.Done, turnUp.Outcome);
        Assert.Equal(["volume mic 0.5 False", "choose head"], sound.Calls);

        Assert.True(await fixes.UndoAsync(turnUp.Undo!));
        Assert.True(await fixes.UndoAsync(choose.Undo!));
        Assert.Equal("volume mic 0.01 True", sound.Calls[2]);
        Assert.Equal("choose mic", sound.Calls[3]);
    }

    [Fact]
    public async Task Privacy_fixes_change_only_the_microphone_switches()
    {
        var before = State(Laptop) with { Privacy = new PrivacyState { DeniedApps = [new CameraApp("App_1", "App")] } };
        var privacy = new FakePrivacy(before.Privacy);
        var fixes = new MicFixes(new FakeSound(new SoundState([], [], [], ServiceState.Running)), privacy, new FakePermission(), new MemoryLog(), Clock);

        await fixes.ApplyAsync(new FixOffer(FixKind.AllowMicrophoneForApps, null, "", ""), before);
        await fixes.ApplyAsync(new FixOffer(FixKind.AllowMicrophoneForDesktopApps, null, "", ""), before);
        var app = await fixes.ApplyAsync(new FixOffer(FixKind.AllowMicrophoneForApp, "App_1", "", ""), before);
        var unknown = await fixes.ApplyAsync(new FixOffer(FixKind.AllowMicrophoneForApp, "Not_listed", "", ""), before);

        Assert.Equal(FixOutcome.Failed, unknown.Outcome);
        Assert.True(await fixes.UndoAsync(app.Undo!));
        Assert.Equal(["apps True", "desktop True", "app App_1 True", "app App_1 False"], privacy.Calls);
    }

    [Fact]
    public async Task The_pc_switch_goes_to_the_helper()
    {
        var permission = new FakePermission();
        var fixes = new MicFixes(new FakeSound(new SoundState([], [], [], ServiceState.Running)), new FakePrivacy(new PrivacyState()), permission, new MemoryLog(), Clock);

        var result = await fixes.ApplyAsync(new FixOffer(FixKind.AllowMicrophoneForPc, null, "", "", NeedsPermission: true), State(Laptop));

        Assert.Equal(FixOutcome.Done, result.Outcome);
        Assert.Equal(FixKind.AllowMicrophoneForPc, Assert.Single(permission.Asked).Kind);
    }

    [Fact]
    public async Task Test_mode_changes_nothing()
    {
        var sound = new FakeSound(new SoundState([], [], [], ServiceState.Running));
        var fixes = new MicFixes(sound, new FakePrivacy(new PrivacyState()), new FakePermission(), new MemoryLog(), Clock, dryRun: true);

        var result = await fixes.ApplyAsync(new FixOffer(FixKind.TurnUpInput, "mic", "", ""), State(Laptop));

        Assert.Equal(FixOutcome.DryRun, result.Outcome);
        Assert.Empty(sound.Calls);
    }

    [Fact]
    public async Task The_problem_owns_only_microphone_undo_steps()
    {
        var problem = new MicProblem(new FakeMic(State(Laptop)), new MicFixes(new FakeSound(new SoundState([], [], [], ServiceState.Running)), new FakePrivacy(new PrivacyState()), new FakePermission(), new MemoryLog()), new MemoryLog());
        await problem.CheckAsync();

        Assert.True(problem.Owns(new UndoStep(FixKind.ChooseInput, "mic", "", Clock.GetUtcNow())));
        Assert.False(problem.Owns(new UndoStep(FixKind.ChooseOutput, "spk", "", Clock.GetUtcNow())));
        Assert.Contains("\"microphone\"", problem.SupportDetails("0.6.0", "Windows 11", Clock.GetUtcNow()), StringComparison.Ordinal);
    }

    [Fact]
    public void The_support_file_hides_bluetooth_headset_names()
    {
        var state = State(new SoundOutput("bt", "Sam's AirPods", OutputKind.Bluetooth, OutputState.Active, true) { Volume = 1, Muted = false });

        var text = SupportFile.ForMicrophone(state, "0.6.0", "Windows 11", Clock.GetUtcNow()).Write();

        Assert.DoesNotContain("Sam", text, StringComparison.Ordinal);
        Assert.Contains("Bluetooth device 1", text, StringComparison.Ordinal);
    }
}
