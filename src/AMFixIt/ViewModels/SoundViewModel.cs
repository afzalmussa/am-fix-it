using System.Collections.ObjectModel;
using System.IO;
using AMFixIt.Core.Configuration;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Platform;
using AMFixIt.Core.Sound;
using AMFixIt.Core.Support;
using AMFixIt.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AMFixIt.ViewModels;

/// <summary>The "No sound" screen: checks, a Fix button for each cause found, a test sound and Undo.</summary>
public sealed partial class SoundViewModel(ISoundSystem sound, SoundFixes fixes, LastFix lastFix, ITestSound tone, IDialogService dialogs, IShell shell, IAppLog log,
    TimeProvider? clock = null) : ObservableObject
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private SoundState? _state;

    public string Heading => SoundText.Heading;

    public ObservableCollection<FindingViewModel> Findings { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    [NotifyCanExecuteChangedFor(nameof(CheckAgainCommand), nameof(PlayTestSoundCommand), nameof(UndoCommand), nameof(SaveDetailsCommand))]
    private bool _isBusy;

    public bool IsIdle => !IsBusy;

    [ObservableProperty]
    private bool _isChecking;

    [ObservableProperty]
    private string _summaryText = SoundText.Checking;

    /// <summary>How the last fix, undo or save went.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNews))]
    private string _newsText = "";

    public bool HasNews => NewsText.Length > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHeard))]
    private string _heardText = "";

    public bool HasHeard => HeardText.Length > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanUndo))]
    [NotifyCanExecuteChangedFor(nameof(UndoCommand))]
    private UndoStep? _pendingUndo;

    public bool CanUndo => PendingUndo is not null;

    public string UndoText => PendingUndo?.Description ?? "";

    partial void OnPendingUndoChanged(UndoStep? value) => OnPropertyChanged(nameof(UndoText));

    public async Task LoadAsync()
    {
        PendingUndo = lastFix.Read() is { } step && IsSound(step.Kind) ? step : null;
        await CheckAsync();
    }

    private static bool IsSound(FixKind kind) => kind is FixKind.ChooseOutput or FixKind.TurnUpOutput or FixKind.TurnUpApp or FixKind.SwitchOnOutput;

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task CheckAgain()
    {
        NewsText = "";
        HeardText = "";
        await CheckAsync();
    }

    private async Task<IReadOnlyList<Finding>> CheckAsync()
    {
        IsBusy = IsChecking = true;
        SummaryText = SoundText.Checking;
        try
        {
            _state = await sound.ReadAsync();
            var found = SoundChecker.Check(_state);
            Findings.Clear();
            foreach (var finding in found)
            {
                Findings.Add(new FindingViewModel(finding, FixAsync));
            }

            SummaryText = SoundText.Summary(
                found.Count(f => f.State == CheckState.Problem),
                found.Count(f => f.State == CheckState.WorthALook),
                found.Count(f => f.State == CheckState.CantTell));
            log.Info($"Sound checked: {string.Join(", ", found.Select(f => $"{f.Id} {f.State}"))}.");
            return found;
        }
        catch (Exception ex)
        {
            log.Error("The sound check didn't finish.", ex);
            _state = null;
            Findings.Clear();
            SummaryText = SoundText.CouldntRead;
            return [];
        }
        finally
        {
            IsBusy = IsChecking = false;
            UpdateFixButtons();
        }
    }

    private async Task FixAsync(FindingViewModel row)
    {
        if (row.Finding.Fix is not { } fix || _state is not { } before || IsBusy)
        {
            return;
        }

        if (!dialogs.Confirm(FixText.FixHeading, fix.WhatChanges, fix.ButtonText, FixText.NotNow))
        {
            log.Info($"The person chose not to {fix.Kind}.");
            return;
        }

        IsBusy = true;
        UpdateFixButtons();
        NewsText = "";
        FixResult result;
        try
        {
            result = await fixes.ApplyAsync(fix, before);
        }
        finally
        {
            IsBusy = false;
        }

        if (result.Undo is { } step)
        {
            lastFix.Save(step);
            PendingUndo = step;
        }

        if (result.Outcome != FixOutcome.Done)
        {
            NewsText = result.Outcome switch
            {
                FixOutcome.PermissionRefused => FixText.Refused,
                FixOutcome.LostTouch => FixText.LostTouch,
                FixOutcome.DryRun => FixText.DryRun,
                _ => FixText.Failed,
            };
            UpdateFixButtons();
            return;
        }

        // Only checking again can say whether it worked.
        var after = await CheckAsync();
        var same = after.FirstOrDefault(f => f.Id == row.Finding.Id);
        NewsText = same is { NeedsAttention: true } ? FixText.NotFixed(row.Title) + Then(same) : FixText.Fixed(row.Title);
        log.Info($"After {fix.Kind}: {same?.State.ToString() ?? "gone"}.");
    }

    private static string Then(Finding finding) => finding.HandOff is { } next ? " " + next : "";

    private void UpdateFixButtons()
    {
        foreach (var row in Findings)
        {
            row.CanFix = !IsBusy;
        }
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
            done = await fixes.UndoAsync(step);
        }
        finally
        {
            IsBusy = false;
        }

        lastFix.Clear();
        PendingUndo = null;
        await CheckAsync();
        NewsText = done ? SoundText.Undone : SoundText.UndoFailed;
    }

    private bool CanUndoNow() => CanUndo && !IsBusy;

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task PlayTestSound()
    {
        IsBusy = true;
        try
        {
            await tone.PlayAsync();
        }
        catch (Exception ex)
        {
            log.Warning("The test sound couldn't be played.", ex);
        }
        finally
        {
            IsBusy = false;
        }

        var heard = dialogs.Confirm(SoundText.HeardHeading, SoundText.HeardBody, SoundText.HeardYes, SoundText.HeardNo);
        log.Info($"The person {(heard ? "heard" : "didn't hear")} the test sound.");
        HeardText = heard ? SoundText.HeardIt : SoundText.NotHeard;
    }

    [RelayCommand]
    private void OpenSoundSettings() => shell.OpenSettings(SoundText.SoundSettingsAddress);

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private void SaveDetails()
    {
        if (_state is not { } state)
        {
            return;
        }

        var now = _clock.GetLocalNow();
        if (dialogs.AskWhereToSave(FixText.SaveDetailsHeading, SupportFile.FileName(SupportFile.SoundProblem, now)) is not { } path)
        {
            return;
        }

        try
        {
            var windows = $"{(OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) ? "Windows 11" : "Windows 10")} ({Environment.OSVersion.Version})";
            File.WriteAllText(path, SupportFile.ForSound(state, AppInfo.Version, windows, now).Write());
            log.Info("Saved the sound details for support.");
            NewsText = FixText.Saved(Path.GetFileName(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.Warning("Couldn't save the details for support.", ex);
            NewsText = FixText.SaveFailed;
        }
    }
}
