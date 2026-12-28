using AMFixIt.Core.Fixing;
using AMFixIt.Core.Sound;

namespace AMFixIt.Tests.Sound;

public class SoundCheckerTests
{
    internal static SoundOutput Speakers(bool isDefault = true) =>
        new("spk", "Speakers", OutputKind.Speakers, OutputState.Active, isDefault) { Volume = 0.6, Muted = false };

    internal static SoundState State(params SoundOutput[] outputs) => new(outputs, [new SoundCard("card", "Realtek(R) Audio", 0)], [], ServiceState.Running);

    private static Finding Get(SoundState state, string id) => SoundChecker.Check(state).Single(f => f.Id == id);

    [Fact]
    public void A_working_PC_has_nothing_to_fix()
    {
        Assert.All(SoundChecker.Check(State(Speakers())), f => Assert.Equal(CheckState.Fine, f.State));
    }

    [Fact]
    public void A_stopped_service_needs_permission_to_restart()
    {
        var finding = Get(State(Speakers()) with { Service = ServiceState.Stopped }, SoundChecker.ServiceId);

        Assert.Equal(CheckState.Problem, finding.State);
        Assert.Equal(FixKind.RestartSoundService, finding.Fix?.Kind);
        Assert.True(finding.Fix?.NeedsPermission);
    }

    [Fact]
    public void Windows_not_answering_is_never_shown_as_fine()
    {
        var state = State(Speakers() with { Volume = null, Muted = null }) with { Service = ServiceState.Unknown };

        Assert.Equal(CheckState.CantTell, Get(state, SoundChecker.ServiceId).State);
        Assert.Equal(CheckState.CantTell, Get(state, SoundChecker.VolumeId).State);
    }

    [Fact]
    public void A_broken_device_points_to_its_driver_without_a_fix()
    {
        var state = State(Speakers()) with { Cards = [new SoundCard("card", "Realtek(R) Audio", 10)] };
        var finding = Get(state, $"{SoundChecker.CardsId}:card");

        Assert.Equal(CheckState.Problem, finding.State);
        Assert.Null(finding.Fix);
        Assert.Contains("AM Update", finding.HandOff);
        Assert.Contains("code 10", finding.Detail);
    }

    [Fact]
    public void No_device_and_no_output_says_so()
    {
        var state = new SoundState([], [], [], ServiceState.Running);

        Assert.Contains(SoundChecker.Check(state), f => f.Id == SoundChecker.CardsId && f.State == CheckState.Problem && f.HandOff is not null);
    }

    [Fact]
    public void No_device_list_is_fine_when_outputs_work()
    {
        var state = State(Speakers()) with { Cards = [] };

        Assert.DoesNotContain(SoundChecker.Check(state), f => f.Id.StartsWith(SoundChecker.CardsId, StringComparison.Ordinal));
    }

    [Fact]
    public void No_output_chosen_picks_the_likeliest_one()
    {
        var state = State(
            Speakers(isDefault: false),
            new SoundOutput("tv", "TV", OutputKind.Screen, OutputState.Active, false),
            new SoundOutput("bt", "Headphones", OutputKind.Bluetooth, OutputState.Active, false));
        var finding = Get(state, SoundChecker.DefaultId);

        Assert.Equal(CheckState.Problem, finding.State);
        Assert.Equal("bt", finding.Fix?.Target);
    }

    [Fact]
    public void Sound_on_a_monitor_is_only_worth_a_look()
    {
        var state = State(Speakers(isDefault: false), new SoundOutput("tv", "TV", OutputKind.Screen, OutputState.Active, true) { Volume = 1, Muted = false });
        var finding = Get(state, SoundChecker.DefaultId);

        Assert.Equal(CheckState.WorthALook, finding.State);
        Assert.False(finding.State == CheckState.Problem);
        Assert.Equal("spk", finding.Fix?.Target);
    }

    [Fact]
    public void A_monitor_with_nothing_else_is_fine()
    {
        var state = State(new SoundOutput("tv", "TV", OutputKind.Screen, OutputState.Active, true) { Volume = 1, Muted = false });

        Assert.Equal(CheckState.Fine, Get(state, SoundChecker.DefaultId).State);
    }

    [Fact]
    public void Headphones_already_in_use_are_fine()
    {
        var state = State(Speakers(isDefault: false), new SoundOutput("bt", "Headphones", OutputKind.Bluetooth, OutputState.Active, true) { Volume = 0.3, Muted = false });

        Assert.Equal(CheckState.Fine, Get(state, SoundChecker.DefaultId).State);
    }

    [Theory]
    [InlineData(0.0, false, CheckState.Problem)]
    [InlineData(0.04, false, CheckState.Problem)]
    [InlineData(0.05, false, CheckState.Fine)]
    [InlineData(0.9, true, CheckState.Problem)]
    public void Muted_or_almost_silent_is_a_problem(double volume, bool muted, CheckState expected)
    {
        var finding = Get(State(Speakers() with { Volume = volume, Muted = muted }), SoundChecker.VolumeId);

        Assert.Equal(expected, finding.State);
        Assert.Equal(expected == CheckState.Problem ? FixKind.TurnUpOutput : null, finding.Fix?.Kind);
    }

    [Fact]
    public void Each_quiet_program_gets_its_own_fix_once()
    {
        var state = State(Speakers()) with
        {
            Apps =
            [
                new AppSound("a", "Teams", 1, true),
                new AppSound("b", "Teams", 1, true),
                new AppSound("c", "Spotify", 0.01, false),
                new AppSound("d", "Edge", 0.7, false),
            ],
        };
        var apps = SoundChecker.Check(state).Where(f => f.Id.StartsWith(SoundChecker.AppsId, StringComparison.Ordinal)).ToList();

        Assert.Equal(["sound.apps:Teams", "sound.apps:Spotify"], apps.Select(a => a.Id));
        Assert.All(apps, a => Assert.Equal("spk", a.Fix?.Output));
    }

    [Fact]
    public void Volume_and_programs_are_left_out_until_there_is_an_output()
    {
        var found = SoundChecker.Check(State(Speakers(isDefault: false) with { State = OutputState.Unplugged }));

        Assert.DoesNotContain(found, f => f.Id is SoundChecker.VolumeId or SoundChecker.DefaultId or SoundChecker.AppsId);
    }

    [Fact]
    public void Only_fixes_that_need_permission_say_so()
    {
        var state = new SoundState(
            [Speakers() with { Muted = true }, new SoundOutput("off", "Line out", OutputKind.Other, OutputState.SwitchedOff, false)],
            [new SoundCard("x", "USB Audio", SoundCard.SwitchedOffCode)],
            [new AppSound("a", "Teams", 1, true)],
            ServiceState.Stopped);

        foreach (var fix in SoundChecker.Check(state).Select(f => f.Fix).OfType<FixOffer>())
        {
            Assert.Equal(PermissionRules.IsAllowed(fix.Kind), fix.NeedsPermission);
        }
    }

    [Fact]
    public void Windows_not_listing_anything_is_not_the_same_as_having_nothing()
    {
        var state = new SoundState([], [], [], ServiceState.Running) { OutputsUnknown = true, CardsUnknown = true };
        var found = SoundChecker.Check(state);

        Assert.Equal(CheckState.CantTell, found.Single(f => f.Id == SoundChecker.OutputsId).State);
        Assert.Equal(CheckState.CantTell, found.Single(f => f.Id == SoundChecker.CardsId).State);
        Assert.DoesNotContain(found, f => f.State == CheckState.Problem);
    }
}
