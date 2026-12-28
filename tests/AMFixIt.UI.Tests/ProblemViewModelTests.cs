using AMFixIt.Core.Fixing;
using AMFixIt.Core.Sound;

namespace AMFixIt.UI.Tests;

/// <summary>The problem screen, tried with the sound problem.</summary>
public class ProblemViewModelTests
{
    [Fact]
    public async Task Opening_the_screen_checks_straight_away()
    {
        var (screen, _, _, _) = Screens.Sound(FakeSoundSystem.Muted());

        await screen.LoadAsync();

        Assert.Equal("1 thing to fix. Click Fix next to each one, starting at the top.", screen.SummaryText);
        Assert.Contains(screen.Findings, f => f.Finding.Id == SoundChecker.VolumeId && f.HasFix);
        Assert.False(screen.IsBusy);
    }

    [Fact]
    public async Task A_fix_asks_first_then_checks_again_and_says_it_worked()
    {
        var (screen, sound, last, dialogs) = Screens.Sound(FakeSoundSystem.Muted());
        await screen.LoadAsync();

        await screen.Findings.Single(f => f.HasFix).FixCommand.ExecuteAsync(null);

        Assert.Single(dialogs.Asked);
        Assert.Equal(["volume spk"], sound.Calls);
        Assert.StartsWith("Fixed: Volume.", screen.NewsText);
        Assert.All(screen.Findings, f => Assert.Equal(CheckState.Fine, f.State));
        Assert.True(screen.CanUndo);
        Assert.Equal("Speakers was unmuted and turned up.", last.Read()?.Description);
    }

    [Fact]
    public async Task Saying_not_now_changes_nothing()
    {
        var (screen, sound, _, dialogs) = Screens.Sound(FakeSoundSystem.Muted());
        dialogs.Answer = false;
        await screen.LoadAsync();

        await screen.Findings.Single(f => f.HasFix).FixCommand.ExecuteAsync(null);

        Assert.Empty(sound.Calls);
        Assert.False(screen.CanUndo);
        Assert.Equal("", screen.NewsText);
    }

    [Fact]
    public async Task A_fix_that_did_not_help_says_so_rather_than_claiming_it_worked()
    {
        var (screen, sound, _, _) = Screens.Sound(FakeSoundSystem.Muted());
        sound.Sticks = false;
        await screen.LoadAsync();

        await screen.Findings.Single(f => f.HasFix).FixCommand.ExecuteAsync(null);

        Assert.StartsWith("The change was made, but checking again shows Volume still isn't right.", screen.NewsText);
    }

    [Fact]
    public async Task Undo_puts_it_back_and_checks_again()
    {
        var (screen, sound, last, _) = Screens.Sound(FakeSoundSystem.Muted());
        await screen.LoadAsync();
        await screen.Findings.Single(f => f.HasFix).FixCommand.ExecuteAsync(null);

        await screen.UndoCommand.ExecuteAsync(null);

        Assert.Equal(FixText.Undone, screen.NewsText);
        Assert.True(sound.State.Default?.Muted);
        Assert.False(screen.CanUndo);
        Assert.Null(last.Read());
    }

    [Theory]
    [InlineData(FixOutcome.PermissionRefused, FixText.Refused)]
    [InlineData(FixOutcome.LostTouch, FixText.LostTouch)]
    [InlineData(FixOutcome.Failed, FixText.Failed)]
    public async Task A_fix_with_permission_that_did_not_happen_says_why(FixOutcome outcome, string expected)
    {
        var (screen, _, _, _) = Screens.Sound(FakeSoundSystem.Muted() with { Service = ServiceState.Stopped }, new FakePermission(outcome));
        await screen.LoadAsync();

        await screen.Findings.Single(f => f.Finding.Id == SoundChecker.ServiceId).FixCommand.ExecuteAsync(null);

        Assert.Equal(expected, screen.NewsText);
        Assert.False(screen.CanUndo);
    }

    [Fact]
    public async Task A_restarted_service_is_checked_again()
    {
        FakeSoundSystem? sound = null;
        var permission = new FakePermission(FixOutcome.Done, () => sound!.State = sound.State with { Service = ServiceState.Running });
        (var screen, sound, _, _) = Screens.Sound(FakeSoundSystem.Muted() with { Service = ServiceState.Stopped }, permission);
        await screen.LoadAsync();

        await screen.Findings.Single(f => f.Finding.Id == SoundChecker.ServiceId).FixCommand.ExecuteAsync(null);

        Assert.StartsWith("Fixed: Windows' sound service.", screen.NewsText);
        Assert.Equal([new PermissionRequest(FixKind.RestartSoundService, null)], permission.Asked);
    }

    [Fact]
    public async Task Test_mode_says_nothing_was_changed()
    {
        var (screen, sound, _, _) = Screens.Sound(FakeSoundSystem.Muted(), dryRun: true);
        await screen.LoadAsync();

        await screen.Findings.Single(f => f.HasFix).FixCommand.ExecuteAsync(null);

        Assert.Equal(FixText.DryRun, screen.NewsText);
        Assert.Empty(sound.Calls);
    }

    [Theory]
    [InlineData(true, SoundText.HeardIt)]
    [InlineData(false, SoundText.NotHeard)]
    public async Task The_test_sound_asks_whether_it_was_heard(bool heard, string expected)
    {
        var (screen, _, _, dialogs) = Screens.Sound(FakeSoundSystem.Muted());
        dialogs.Answer = heard;
        await screen.LoadAsync();

        await screen.Actions[0].Run.ExecuteAsync(null);

        Assert.Equal(expected, screen.AfterText);
    }

    [Fact]
    public async Task Details_for_support_are_saved_where_the_person_chose()
    {
        var (screen, _, _, dialogs) = Screens.Sound(FakeSoundSystem.Muted());
        var folder = Path.Combine(Path.GetTempPath(), "amfixit-ui-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        dialogs.SaveTo = Path.Combine(folder, "details.json");
        await screen.LoadAsync();

        screen.SaveDetailsCommand.Execute(null);

        var saved = AMFixIt.Core.Support.SupportFile.Read(File.ReadAllText(dialogs.SaveTo));
        Assert.Equal("sound", saved?.Problem);
        Assert.Contains("details.json", screen.NewsText);
    }
}
