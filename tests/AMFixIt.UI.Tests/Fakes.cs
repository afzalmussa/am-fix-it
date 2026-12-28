using AMFixIt.Core.Configuration;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Platform;
using AMFixIt.Core.Printing;
using AMFixIt.Core.Sound;
using AMFixIt.Services;
using AMFixIt.ViewModels;

namespace AMFixIt.UI.Tests;

internal sealed class MemoryLog : IAppLog
{
    public List<string> Lines { get; } = [];

    public string LogDirectory => "logs";

    public string CurrentLogFile => Path.Combine(LogDirectory, "fixit-2026-12-28.log");

    public void Write(LogLevel level, string message, Exception? exception = null)
    {
        lock (Lines)
        {
            Lines.Add($"{level}: {message}{(exception is null ? "" : $" {exception}")}");
        }
    }
}

internal sealed class FakeShell : IShell
{
    public List<string> Opened { get; } = [];

    public void OpenFolder(string path) => Opened.Add(path);

    public void OpenFile(string path) => Opened.Add(path);

    public void OpenWebsite(string address) => Opened.Add(address);

    public void OpenSettings(string address) => Opened.Add(address);

    public void OpenDeviceManager() => Opened.Add("Device Manager");

    public void OpenSignInPage() => Opened.Add("sign-in page");
}

internal sealed class FakeDialogs : IDialogService
{
    public List<string> Asked { get; } = [];

    public List<string> Shown { get; } = [];

    /// <summary>What every question is answered with.</summary>
    public bool Answer { get; set; } = true;

    public string? SaveTo { get; set; }

    public void ShowMessage(string title, string message) => Shown.Add(message);

    public bool Confirm(string heading, string body, string yesText, string noText)
    {
        Asked.Add(body);
        return Answer;
    }

    public string? AskWhereToSave(string title, string suggestedName) => SaveTo;

    public int LicenceShown { get; private set; }

    public void ShowLicence() => LicenceShown++;

    public int HistoryShown { get; private set; }

    public void ShowHistory(HistoryViewModel history)
    {
        history.Load();
        HistoryShown++;
    }

    public List<WifiWatchViewModel> Watches { get; } = [];

    public void ShowWifiWatch(WifiWatchViewModel watch) => Watches.Add(watch);
}

/// <summary>Sound settings in memory. Fixes change the state the way Windows would.</summary>
internal sealed class FakeSoundSystem(SoundState state) : ISoundSystem
{
    public SoundState State { get; set; } = state;

    public List<string> Calls { get; } = [];

    /// <summary>When false, changes are accepted but nothing really changes, like a fix that doesn't help.</summary>
    public bool Sticks { get; set; } = true;

    public static SoundState Muted() => new(
        [
            new SoundOutput("spk", "Speakers", OutputKind.Speakers, OutputState.Active, true) { Volume = 0.6, Muted = true },
            new SoundOutput("tv", "TV", OutputKind.Screen, OutputState.Active, false) { Volume = 1, Muted = false },
        ],
        [new SoundCard("card", "Realtek(R) Audio", 0)],
        [new AppSound("s1", "Spotify", 1, false)],
        ServiceState.Running);

    public Task<SoundState> ReadAsync(CancellationToken stop = default) => Task.FromResult(State);

    public bool ChooseOutput(string output) => Change($"choose {output}", s => s with { Outputs = s.Outputs.Select(o => o with { IsDefault = o.Id == output }).ToList() });

    public bool SetOutputVolume(string output, double? volume, bool? muted) => Change($"volume {output}", s => s with
    {
        Outputs = s.Outputs.Select(o => o.Id == output ? o with { Volume = volume ?? o.Volume, Muted = muted ?? o.Muted } : o).ToList(),
    });

    public bool SetAppVolume(string output, string session, double? volume, bool? muted) => Change($"app {session}", s => s with
    {
        Apps = s.Apps.Select(a => a.Session == session ? a with { Volume = volume ?? a.Volume, Muted = muted ?? a.Muted } : a).ToList(),
    });

    public bool SwitchOutput(string output, bool on) => Change($"switch {output} {on}", s => s with
    {
        Outputs = s.Outputs.Select(o => o.Id == output ? o with { State = on ? OutputState.Active : OutputState.SwitchedOff } : o).ToList(),
    });

    private bool Change(string call, Func<SoundState, SoundState> change)
    {
        Calls.Add(call);
        if (Sticks)
        {
            State = change(State);
        }

        return true;
    }
}

internal sealed class FakePermission(FixOutcome outcome = FixOutcome.Done, Action? then = null) : IPermissionHelper
{
    public List<PermissionRequest> Asked { get; } = [];

    public Task<FixOutcome> RunAsync(PermissionRequest request, CancellationToken stop = default)
    {
        Asked.Add(request);
        then?.Invoke();
        return Task.FromResult(outcome);
    }
}

internal sealed class FakeTone : ITestSound
{
    public int Played { get; private set; }

    public Task PlayAsync()
    {
        Played++;
        return Task.CompletedTask;
    }
}

internal sealed class FakePrinterSystem(PrinterState state) : IPrinterSystem
{
    public PrinterState State { get; set; } = state;

    public List<string> Calls { get; } = [];

    public static PrinterState PdfChosen() => new(
        [new Printer("Microsoft Print to PDF", "PORTPROMPT:", true), new Printer("HP DeskJet", "USB001", false)],
        ServiceState.Running);

    public Task<PrinterState> ReadAsync(CancellationToken stop = default) => Task.FromResult(State);

    public bool ChoosePrinter(string name)
    {
        Calls.Add($"choose {name}");
        State = State with { Printers = State.Printers.Select(p => p with { IsDefault = p.Name == name }).ToList() };
        return true;
    }

    public bool PrintTestPage(string name)
    {
        Calls.Add($"test page {name}");
        return true;
    }
}

internal static class Screens
{
    public static (ProblemViewModel Screen, FakePrinterSystem Printers, LastFix Last, FakeDialogs Dialogs) Printer(PrinterState state, IPermissionHelper? permission = null)
    {
        var printers = new FakePrinterSystem(state);
        var log = new MemoryLog();
        var last = new LastFix(Path.Combine(Path.GetTempPath(), "amfixit-ui-tests", Guid.NewGuid().ToString("N"), "last-fix.json"), log);
        var dialogs = new FakeDialogs();
        var problem = new PrinterProblem(printers, new PrinterFixes(printers, permission ?? new FakePermission(), log), log);
        var screen = new ProblemViewModel(problem, PrinterActions.Make(problem, printers, new FakeShell(), log), last, dialogs, log);
        return (screen, printers, last, dialogs);
    }

    public static (ProblemViewModel Screen, FakeSoundSystem Sound, LastFix Last, FakeDialogs Dialogs) Sound(SoundState state, IPermissionHelper? permission = null, bool dryRun = false)
    {
        var sound = new FakeSoundSystem(state);
        var log = new MemoryLog();
        var last = new LastFix(Path.Combine(Path.GetTempPath(), "amfixit-ui-tests", Guid.NewGuid().ToString("N"), "last-fix.json"), log);
        var dialogs = new FakeDialogs();
        var problem = new SoundProblem(sound, new SoundFixes(sound, permission ?? new FakePermission(), log, dryRun: dryRun), log);
        var screen = new ProblemViewModel(problem, SoundActions.Make(new FakeTone(), dialogs, new FakeShell(), log), last, dialogs, log);
        return (screen, sound, last, dialogs);
    }

    public static MainViewModel Home(ProblemViewModel sound, AppOptions? options = null, ProblemViewModel? printer = null) => new(new MemoryLog(), new FakeShell(), options ?? AppOptions.Default,
    [
        new(FixText.Problems.Sound, FixText.Problems.SoundDescription, sound),
        new(FixText.Problems.Printer, FixText.Problems.PrinterDescription, printer),
        new(FixText.Problems.Internet, FixText.Problems.InternetDescription, null),
        new(FixText.Problems.Camera, FixText.Problems.CameraDescription, null),
    ]);
}
