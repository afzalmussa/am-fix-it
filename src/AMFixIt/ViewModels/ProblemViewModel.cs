using System.Collections.ObjectModel;
using System.IO;
using AMFixIt.Core.Configuration;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Support;
using AMFixIt.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AMFixIt.ViewModels;

/// <summary>One of the extra buttons on a problem's screen, such as "Play a test sound".</summary>
public sealed partial class ActionViewModel(ProblemAction action, ProblemViewModel screen) : ObservableObject
{
    public string Text => action.Text;

    public bool IsLink => action.IsLink;

    public bool IsButton => !action.IsLink;

    public IAsyncRelayCommand Run { get; } = new AsyncRelayCommand(() => screen.RunActionAsync(action), () => screen.IsIdle);
}

/// <summary>
/// The screen for one problem: what each check found, a Fix button for each cause, extra buttons such as a test sound,
/// and Undo. The same for every problem.
/// </summary>
public sealed partial class ProblemViewModel : ObservableObject
{
    private readonly IProblem _problem;
    private readonly LastFix _lastFix;
    private readonly IDialogService _dialogs;
    private readonly IAppLog _log;
    private readonly TimeProvider _clock;

    private readonly IProGate _pro;
    private readonly Action? _getPro;
    private readonly FixHistory? _history;
    private IReadOnlyList<Finding> _found = [];

    /// <param name="pro">Whether Pro is on. Left out, every fix can be made.</param>
    /// <param name="getPro">Opens the licence window, for "Fix it with Pro".</param>
    public ProblemViewModel(IProblem problem, IReadOnlyList<ProblemAction> actions, LastFix lastFix, IDialogService dialogs, IAppLog log,
        TimeProvider? clock = null, IProGate? pro = null, Action? getPro = null, FixHistory? history = null)
    {
        _history = history;
        _pro = pro ?? new AlwaysPro();
        _getPro = getPro;
        _problem = problem;
        _lastFix = lastFix;
        _dialogs = dialogs;
        _log = log;
        _clock = clock ?? TimeProvider.System;
        Actions = actions.Select(a => new ActionViewModel(a, this)).ToList();
        _summaryText = problem.CheckingText;
    }

    public string Heading => _problem.Heading;

    public string Name => _problem.Name;

    public IReadOnlyList<ActionViewModel> Actions { get; }

    public ObservableCollection<FindingViewModel> Findings { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    [NotifyCanExecuteChangedFor(nameof(CheckAgainCommand), nameof(UndoCommand), nameof(SaveDetailsCommand), nameof(FixAllCommand), nameof(SaveReportCommand))]
    private bool _isBusy;

    public bool IsIdle => !IsBusy;

    partial void OnIsBusyChanged(bool value)
    {
        foreach (var row in Findings)
        {
            row.CanFix = !value;
        }

        foreach (var action in Actions)
        {
            action.Run.NotifyCanExecuteChanged();
        }
    }

    [ObservableProperty]
    private string _summaryText;

    /// <summary>How the last fix, undo or save went.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNews))]
    private string _newsText = "";

    public bool HasNews => NewsText.Length > 0;

    /// <summary>What an extra button found, such as whether the test sound was heard.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAfter))]
    private string _afterText = "";

    public bool HasAfter => AfterText.Length > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanUndo), nameof(UndoText))]
    [NotifyCanExecuteChangedFor(nameof(UndoCommand))]
    private UndoStep? _pendingUndo;

    public bool CanUndo => PendingUndo is not null;

    public string UndoText => PendingUndo?.Description ?? "";

    public async Task LoadAsync()
    {
        PendingUndo = _lastFix.Read() is { } step && _problem.Owns(step) ? step : null;
        NewsText = "";
        AfterText = "";
        await CheckAsync();
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task CheckAgain()
    {
        NewsText = "";
        AfterText = "";
        await CheckAsync();
    }

    private async Task<IReadOnlyList<Finding>?> CheckAsync()
    {
        IsBusy = true;
        SummaryText = _problem.CheckingText;
        try
        {
            var found = await _problem.CheckAsync();
            _found = found;
            ShowFindings();

            SummaryText = _problem.Summary(found);
            return found;
        }
        catch (Exception ex)
        {
            _log.Error($"The {_problem.Name} check didn't finish.", ex);
            _found = [];
            Findings.Clear();
            SummaryText = _problem.CouldntReadText;
            return null;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>"Fix it for me" shows when there's more than nothing to fix.</summary>
    public bool CanFixAll => _found.Any(IsFixable);

    public string FixAllText => _pro.IsPro ? FixText.FixAll : $"{FixText.FixAll} (Pro)";

    public string SaveReportText => _pro.IsPro ? FixText.SaveReport : $"{FixText.SaveReport} (Pro)";

    private static bool IsFixable(Finding finding) => finding is { State: CheckState.Problem, Fix: not null };

    private void ShowFindings()
    {
        OnPropertyChanged(nameof(CanFixAll));
        OnPropertyChanged(nameof(FixAllText));
        OnPropertyChanged(nameof(SaveReportText));
        Findings.Clear();
        foreach (var finding in _found)
        {
            Findings.Add(new FindingViewModel(finding, FixAsync, finding.Fix is { } fix && ProFixes.IsPro(fix.Kind) && !_pro.IsPro));
        }
    }

    /// <summary>Call when Pro is switched on or off, so the buttons change without checking again.</summary>
    public void ProChanged() => ShowFindings();

    private async Task FixAsync(FindingViewModel row)
    {
        if (row.Finding.Fix is not { } fix || IsBusy)
        {
            return;
        }

        if (row.NeedsPro)
        {
            _log.Info($"The person clicked {fix.Kind}, which needs Pro.");
            _getPro?.Invoke();
            return;
        }

        if (!_dialogs.Confirm(FixText.FixHeading, fix.WhatChanges, fix.ButtonText, FixText.NotNow))
        {
            _log.Info($"The person chose not to {fix.Kind}.");
            return;
        }

        NewsText = "";
        var (outcome, same) = await ApplyOneAsync(row.Finding);
        if (outcome != FixOutcome.Done)
        {
            NewsText = Why(outcome);
            return;
        }

        NewsText = same is { NeedsAttention: true } ? FixText.NotFixed(row.Title) + (same.HandOff is { } next ? " " + next : "") : FixText.Fixed(row.Title);
    }

    private static string Why(FixOutcome outcome) => outcome switch
    {
        FixOutcome.PermissionRefused => FixText.Refused,
        FixOutcome.LostTouch => FixText.LostTouch,
        FixOutcome.DryRun => FixText.DryRun,
        _ => FixText.Failed,
    };

    /// <summary>Makes one fix, checks again, and writes it in the history.</summary>
    /// <returns>How it went, and the same check afterwards (null if it's gone, which means fine).</returns>
    private async Task<(FixOutcome Outcome, Finding? After)> ApplyOneAsync(Finding finding)
    {
        var fix = finding.Fix!;
        IsBusy = true;
        FixResult result;
        try
        {
            result = await _problem.ApplyAsync(fix);
        }
        catch (Exception ex)
        {
            _log.Error($"{fix.Kind} didn't finish.", ex);
            result = FixResult.Failed;
        }
        finally
        {
            IsBusy = false;
        }

        if (result.Undo is { } step)
        {
            _lastFix.Save(step);
            PendingUndo = step;
        }

        Finding? same = null;
        if (result.Outcome == FixOutcome.Done)
        {
            // Only checking again can say whether it worked.
            var after = await CheckAsync();
            same = after?.FirstOrDefault(f => f.Id == finding.Id);
            _log.Info($"After {fix.Kind}: {same?.State.ToString() ?? "gone"}.");
        }

        _history?.Add(new HistoryEntry(_clock.GetUtcNow(), _problem.Name, finding.Title, fix.Kind, result.Outcome,
            result.Outcome == FixOutcome.Done && same is not { NeedsAttention: true }) { Undo = result.Undo });
        return (result.Outcome, same);
    }

    /// <summary>
    /// Pro: fixes each problem in turn. The checks stop at the first broken link, so fixing one can uncover the next,
    /// which is why it checks again and picks again each time rather than working down a fixed list.
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task FixAll()
    {
        if (!_pro.IsPro)
        {
            _log.Info("The person clicked Fix it for me, which needs Pro.");
            _getPro?.Invoke();
            return;
        }

        if (!_dialogs.Confirm(FixText.FixAllHeading, FixText.FixAllBody, FixText.FixAllYes, FixText.NotNow))
        {
            return;
        }

        _log.Info("Fix it for me started.");
        NewsText = "";
        var tried = new HashSet<string>();
        var fixedTitles = new List<string>();
        var stillWrong = new List<string>();

        // Each check has at most one fix, so the number of checks is a safe limit.
        for (var round = 0; round < 12 && _found.FirstOrDefault(f => IsFixable(f) && tried.Add(f.Id)) is { } next; round++)
        {
            var (outcome, same) = await ApplyOneAsync(next);
            if (outcome != FixOutcome.Done)
            {
                NewsText = (fixedTitles.Count > 0 ? FixText.FixedAll(fixedTitles, []) + " " : "") + Why(outcome);
                return;
            }

            (same is { NeedsAttention: true } ? stillWrong : fixedTitles).Add(next.Title);
        }

        NewsText = FixText.FixedAll(fixedTitles, stillWrong);
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private void SaveReport()
    {
        if (!_pro.IsPro)
        {
            _log.Info("The person clicked Save a report, which needs Pro.");
            _getPro?.Invoke();
            return;
        }

        var now = _clock.GetLocalNow();
        if (_dialogs.AskWhereToSave(FixText.SaveReportHeading, Report.FileName(_problem.Name, now)) is not { } path)
        {
            return;
        }

        var text = Report.Write(_problem.Heading, SummaryText, _found, _history?.Read().Where(h => h.Problem == _problem.Name) ?? [], AppInfo.Version, WindowsName(), now);
        try
        {
            File.WriteAllText(path, text);
            _log.Info($"Saved a {_problem.Name} report.");
            NewsText = FixText.ReportSaved(Path.GetFileName(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Warning("Couldn't save the report.", ex);
            NewsText = FixText.SaveFailed;
        }
    }

    private static string WindowsName() =>
        $"{(OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) ? "Windows 11" : "Windows 10")} ({Environment.OSVersion.Version})";

    /// <summary>Whether a step saved in the history belongs to this screen's problem.</summary>
    public bool Owns(UndoStep step) => _problem.Owns(step);

    /// <summary>Undoes a fix from the history, then checks again.</summary>
    public async Task<bool> UndoFromHistoryAsync(UndoStep step)
    {
        IsBusy = true;
        bool done;
        try
        {
            done = await _problem.UndoAsync(step);
        }
        finally
        {
            IsBusy = false;
        }

        if (done)
        {
            _history?.MarkUndone(step);
            if (PendingUndo == step)
            {
                _lastFix.Clear();
                PendingUndo = null;
            }
        }

        return done;
    }

    [RelayCommand(CanExecute = nameof(CanUndoNow))]
    private async Task Undo()
    {
        if (PendingUndo is not { } step)
        {
            return;
        }

        IsBusy = true;
        bool done;
        try
        {
            done = await _problem.UndoAsync(step);
        }
        finally
        {
            IsBusy = false;
        }

        if (done)
        {
            _history?.MarkUndone(step);
        }

        _lastFix.Clear();
        PendingUndo = null;
        await CheckAsync();
        NewsText = done ? FixText.Undone : FixText.UndoFailed;
    }

    private bool CanUndoNow() => CanUndo && !IsBusy;

    internal async Task RunActionAsync(ProblemAction action)
    {
        IsBusy = true;
        string? after;
        try
        {
            after = await action.Run();
        }
        catch (Exception ex)
        {
            _log.Warning($"\"{action.Text}\" didn't finish.", ex);
            after = FixText.ActionFailed;
        }
        finally
        {
            IsBusy = false;
        }

        if (after is not null)
        {
            AfterText = after;
        }
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private void SaveDetails()
    {
        var now = _clock.GetLocalNow();
        if (_problem.SupportDetails(AppInfo.Version, WindowsName(), now) is not { } details ||
            _dialogs.AskWhereToSave(FixText.SaveDetailsHeading, SupportFile.FileName(_problem.Name, now)) is not { } path)
        {
            return;
        }

        try
        {
            File.WriteAllText(path, details);
            _log.Info($"Saved the {_problem.Name} details for support.");
            NewsText = FixText.Saved(Path.GetFileName(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Warning("Couldn't save the details for support.", ex);
            NewsText = FixText.SaveFailed;
        }
    }
}
