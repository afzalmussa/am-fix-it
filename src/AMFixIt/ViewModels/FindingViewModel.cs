using AMFixIt.Core.Fixing;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AMFixIt.ViewModels;

/// <summary>One line of what a check found.</summary>
public sealed partial class FindingViewModel(Finding finding, Func<FindingViewModel, Task> fix) : ObservableObject
{
    public Finding Finding { get; } = finding;

    public string Title => Finding.Title;

    public string Detail => Finding.Detail;

    public CheckState State => Finding.State;

    public string StateText => FixText.StateText(Finding.State);

    public bool HasFix => Finding.Fix is not null;

    public string ButtonText => Finding.Fix?.ButtonText ?? "";

    public string FixName => $"{Finding.Fix?.ButtonText}: {Finding.Title}";

    public bool NeedsPermission => Finding.Fix?.NeedsPermission == true;

    public string HandOff => Finding.HandOff ?? "";

    public bool HasHandOff => Finding.HandOff is not null;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FixCommand))]
    private bool _canFix = true;

    [RelayCommand(CanExecute = nameof(CanFix))]
    private Task Fix() => fix(this);
}
