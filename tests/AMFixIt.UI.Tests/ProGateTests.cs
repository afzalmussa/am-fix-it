using AMFixIt.Core.Fixing;
using AMFixIt.Core.Sound;
using AMFixIt.ViewModels;

namespace AMFixIt.UI.Tests;

internal sealed class SwitchablePro : IProGate
{
    public bool IsPro { get; set; }
}

public class ProGateTests
{
    private static (ProblemViewModel Screen, FakePermission Permission, FakeDialogs Dialogs, SwitchablePro Pro, FakeSoundSystem Sound) Make()
    {
        var sound = new FakeSoundSystem(FakeSoundSystem.Muted() with { Service = ServiceState.Stopped });
        var log = new MemoryLog();
        var permission = new FakePermission();
        var dialogs = new FakeDialogs();
        var pro = new SwitchablePro();
        var last = new LastFix(Path.Combine(Path.GetTempPath(), "amfixit-ui-tests", Guid.NewGuid().ToString("N"), "last-fix.json"), log);
        var screen = new ProblemViewModel(new SoundProblem(sound, new SoundFixes(sound, permission, log), log),
            SoundActions.Make(new FakeTone(), dialogs, new FakeShell(), log), last, dialogs, log, pro: pro, getPro: dialogs.ShowLicence);
        return (screen, permission, dialogs, pro, sound);
    }

    [Fact]
    public async Task In_the_free_version_a_pro_fix_says_how_to_do_it_and_offers_pro()
    {
        var (screen, permission, dialogs, _, _) = Make();
        await screen.LoadAsync();

        var row = screen.Findings.Single(f => f.Finding.Id == SoundChecker.ServiceId);
        Assert.True(row.NeedsPro);
        Assert.Equal(ProFixes.ButtonText, row.ButtonText);
        Assert.False(row.NeedsPermission);
        Assert.Contains("Windows Audio", row.HandOff, StringComparison.Ordinal);

        await row.FixCommand.ExecuteAsync(null);

        Assert.Equal(1, dialogs.LicenceShown);
        Assert.Empty(permission.Asked);
        Assert.Empty(dialogs.Asked);
    }

    [Fact]
    public async Task Simple_fixes_work_in_the_free_version()
    {
        var (screen, _, _, _, sound) = Make();
        sound.State = sound.State with { Service = ServiceState.Running };
        await screen.LoadAsync();

        var row = screen.Findings.Single(f => f.HasFix);
        Assert.False(row.NeedsPro);
        await row.FixCommand.ExecuteAsync(null);

        Assert.Equal(["volume spk"], sound.Calls);
    }

    [Fact]
    public async Task Switching_pro_on_changes_the_buttons_without_checking_again()
    {
        var (screen, permission, _, pro, _) = Make();
        await screen.LoadAsync();

        pro.IsPro = true;
        screen.ProChanged();

        var row = screen.Findings.Single(f => f.Finding.Id == SoundChecker.ServiceId);
        Assert.False(row.NeedsPro);
        Assert.True(row.NeedsPermission);
        await row.FixCommand.ExecuteAsync(null);
        Assert.Equal(FixKind.RestartSoundService, permission.Asked.Single().Kind);
    }
}
