using AMFixIt.Core.Configuration;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Sound;
using AMFixIt.ViewModels;

namespace AMFixIt.UI.Tests;

public class ProExtrasTests
{
    private static (ProblemViewModel Screen, FakeSoundSystem Sound, FakeDialogs Dialogs, FakePermission Permission, FixHistory History, SwitchablePro Pro) Make(SoundState state)
    {
        var sound = new FakeSoundSystem(state);
        var log = new MemoryLog();
        var folder = Path.Combine(Path.GetTempPath(), "amfixit-ui-tests", Guid.NewGuid().ToString("N"));
        var last = new LastFix(Path.Combine(folder, "last-fix.json"), log);
        var history = new FixHistory(Path.Combine(folder, "history.json"), log);
        var dialogs = new FakeDialogs();
        var pro = new SwitchablePro { IsPro = true };
        FakePermission? permission = null;
        permission = new FakePermission(FixOutcome.Done, () => sound.State = sound.State with { Service = ServiceState.Running });
        var screen = new ProblemViewModel(new SoundProblem(sound, new SoundFixes(sound, permission, log), log),
            SoundActions.Make(new FakeTone(), dialogs, new FakeShell(), log), last, dialogs, log, pro: pro, getPro: dialogs.ShowLicence, history: history);
        return (screen, sound, dialogs, permission, history, pro);
    }

    [Fact]
    public async Task Fix_it_for_me_fixes_one_problem_after_another_with_one_question()
    {
        // The service is checked first and hides the rest, so the volume only shows up once it's restarted.
        var (screen, sound, dialogs, permission, history, _) = Make(FakeSoundSystem.Muted() with { Service = ServiceState.Stopped });
        await screen.LoadAsync();
        Assert.True(screen.CanFixAll);

        await screen.FixAllCommand.ExecuteAsync(null);

        Assert.Single(dialogs.Asked);
        Assert.Equal(FixKind.RestartSoundService, permission.Asked.Single().Kind);
        Assert.Equal(["volume spk"], sound.Calls);
        Assert.StartsWith("Fixed: Windows' sound service, Volume.", screen.NewsText);
        Assert.False(screen.CanFixAll);
        Assert.Equal(2, history.Read().Count);
    }

    [Fact]
    public async Task Fix_it_for_me_stops_when_windows_is_told_no()
    {
        var (screen, sound, _, _, _, _) = Make(FakeSoundSystem.Muted() with { Service = ServiceState.Stopped });
        var log = new MemoryLog();
        var refused = new FakePermission(FixOutcome.PermissionRefused);
        var folder = Path.Combine(Path.GetTempPath(), "amfixit-ui-tests", Guid.NewGuid().ToString("N"));
        screen = new ProblemViewModel(new SoundProblem(sound, new SoundFixes(sound, refused, log), log), [], new LastFix(Path.Combine(folder, "l.json"), log),
            new FakeDialogs(), log, pro: new SwitchablePro { IsPro = true });
        await screen.LoadAsync();

        await screen.FixAllCommand.ExecuteAsync(null);

        Assert.Equal(FixText.Refused, screen.NewsText);
        Assert.Empty(sound.Calls);
    }

    [Fact]
    public async Task In_the_free_version_the_extras_open_the_licence_window()
    {
        var (screen, sound, dialogs, _, _, pro) = Make(FakeSoundSystem.Muted());
        pro.IsPro = false;
        await screen.LoadAsync();

        Assert.EndsWith("(Pro)", screen.FixAllText);
        await screen.FixAllCommand.ExecuteAsync(null);
        screen.SaveReportCommand.Execute(null);

        Assert.Equal(2, dialogs.LicenceShown);
        Assert.Empty(sound.Calls);
    }

    [Fact]
    public async Task The_report_is_saved_where_the_person_chose()
    {
        var (screen, _, dialogs, _, _, _) = Make(FakeSoundSystem.Muted());
        var folder = Path.Combine(Path.GetTempPath(), "amfixit-ui-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        dialogs.SaveTo = Path.Combine(folder, "report.txt");
        await screen.LoadAsync();
        await screen.Findings.Single(f => f.HasFix).FixCommand.ExecuteAsync(null);

        screen.SaveReportCommand.Execute(null);

        var text = File.ReadAllText(dialogs.SaveTo);
        Assert.Contains("AM Fix It report: No sound", text, StringComparison.Ordinal);
        Assert.Contains("Fixed: Volume", text, StringComparison.Ordinal);
        Assert.StartsWith("Saved report.txt.", screen.NewsText);
    }

    [Fact]
    public async Task A_past_fix_is_undone_from_the_history()
    {
        var (screen, sound, dialogs, _, history, _) = Make(FakeSoundSystem.Muted());
        await screen.LoadAsync();
        await screen.Findings.Single(f => f.HasFix).FixCommand.ExecuteAsync(null);
        var list = new HistoryViewModel(history, [screen], new MemoryLog());
        list.Load();

        var row = Assert.Single(list.Rows);
        Assert.True(row.CanUndo);
        await row.UndoCommand.ExecuteAsync(null);

        Assert.True(sound.State.Default?.Muted);
        Assert.Equal(FixText.Undone, list.NewsText);
        Assert.False(list.Rows.Single().CanUndo);
        Assert.False(screen.CanUndo);
    }

    [Fact]
    public void Past_fixes_needs_pro_in_the_header()
    {
        var dialogs = new FakeDialogs();
        var log = new MemoryLog();
        var history = new HistoryViewModel(new FixHistory(Path.Combine(Path.GetTempPath(), "amfixit-ui-tests", Guid.NewGuid().ToString("N"), "h.json"), log), [], log);
        var manager = new AMFixIt.Core.Licensing.LicenceManager(new ScriptedLicenceService(), new MemoryStore(), log, false);
        var main = new MainViewModel(log, new FakeShell(), AppOptions.Default, [], manager, dialogs, new AppSettings(), history);

        main.OpenHistoryCommand.Execute(null);

        Assert.Equal(1, dialogs.LicenceShown);
        Assert.Equal(0, dialogs.HistoryShown);
        Assert.EndsWith("(Pro)", main.HistoryText);
    }
}
