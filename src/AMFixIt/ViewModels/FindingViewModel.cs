using AMFixIt.Core.Fixing;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AMFixIt.ViewModels;

/// <summary>One line of what a check found.</summary>
/// <param name="needsPro">The fix is a Pro one and Pro isn't on, so the button offers Pro and the steps say how to do it by hand.</param>
public sealed partial class FindingViewModel(Finding finding, Func<FindingViewModel, Task> fix, bool needsPro = false) : ObservableObject
{
    public bool NeedsPro { get; } = needsPro && finding.Fix is not null;

    public Finding Finding { get; } = finding;

    public string Title => Finding.Title;

    public string Detail => Finding.Detail;

    public CheckState State => Finding.State;

    public string StateText => FixText.StateText(Finding.State);

    public bool HasFix => Finding.Fix is not null;

    public string ButtonText => NeedsPro ? ProFixes.ButtonText : Finding.Fix?.ButtonText ?? "";

    public string FixName => $"{Finding.Fix?.ButtonText}: {Finding.Title}";

    public bool NeedsPermission => Finding.Fix?.NeedsPermission == true && !NeedsPro;

    public string HandOff => string.Join(" ", new[] { Finding.HandOff, NeedsPro ? ProFixes.Steps(Finding.Fix!.Kind) : null }.Where(t => !string.IsNullOrEmpty(t)));

    public bool HasHandOff => HandOff.Length > 0;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FixCommand))]
    private bool _canFix = true;

    [RelayCommand(CanExecute = nameof(CanFix))]
    private Task Fix() => fix(this);
}
