using System.Collections.ObjectModel;
using System.Globalization;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AMFixIt.ViewModels;

/// <summary>One past fix in the history window.</summary>
public sealed partial class HistoryRowViewModel(HistoryEntry entry, Func<HistoryRowViewModel, Task> undo) : ObservableObject
{
    private static readonly CultureInfo UkEnglish = CultureInfo.GetCultureInfo("en-GB");

    public HistoryEntry Entry { get; } = entry;

    public string When => Entry.At.ToLocalTime().ToString("d MMM yyyy, HH:mm", UkEnglish);

    public string Text => FixText.HistoryLine(Entry);

    public string Description => Entry.Undo?.Description ?? "";

    public bool CanUndo => Entry.CanUndo;

    public string UndoName => $"Undo: {Entry.Title}";

    [RelayCommand]
    private Task Undo() => undo(this);
}

/// <summary>Pro: every past fix, newest first, with Undo on the ones that can be undone.</summary>
public sealed partial class HistoryViewModel(FixHistory history, IReadOnlyList<ProblemViewModel> screens, IAppLog log) : ObservableObject
{
    public ObservableCollection<HistoryRowViewModel> Rows { get; } = [];

    public bool IsEmpty => Rows.Count == 0;

    public string EmptyText => FixText.HistoryEmpty;

    [ObservableProperty]
    private string _newsText = "";

    public void Load()
    {
        Rows.Clear();
        foreach (var entry in history.Read())
        {
            Rows.Add(new HistoryRowViewModel(entry, UndoAsync));
        }

        OnPropertyChanged(nameof(IsEmpty));
    }

    private async Task UndoAsync(HistoryRowViewModel row)
    {
        if (row.Entry.Undo is not { } step || screens.FirstOrDefault(s => s.Owns(step)) is not { } screen)
        {
            return;
        }

        log.Info($"Undoing from the history: {step.Kind}.");
        var done = await screen.UndoFromHistoryAsync(step);
        NewsText = done ? FixText.Undone : FixText.UndoFailed;
        Load();
    }
}
