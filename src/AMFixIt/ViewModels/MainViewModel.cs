using System.IO;
using AMFixIt.Core.Configuration;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AMFixIt.ViewModels;

/// <summary>One of the problems on the first screen.</summary>
public sealed class ProblemViewModel(string title, string description, IAsyncRelayCommand? open)
{
    public string Title { get; } = title;

    public string Description { get; } = description;

    /// <summary>Problems that aren't built yet are shown, but can't be opened.</summary>
    public bool IsReady => open is not null;

    public string ReadyText => IsReady ? "" : FixText.NotReady;

    public IAsyncRelayCommand Open { get; } = open ?? new AsyncRelayCommand(() => Task.CompletedTask, () => false);
}

public sealed partial class MainViewModel : ObservableObject
{
    public const string WebsiteAddress = "https://www.amsoftware.uk";

    private readonly IAppLog _log;
    private readonly IShell _shell;

    public MainViewModel(IAppLog log, IShell shell, AppOptions options, SoundViewModel sound)
    {
        _log = log;
        _shell = shell;
        IsDryRun = options.DryRun;
        Sound = sound;
        Problems =
        [
            new(FixText.Problems.Sound, FixText.Problems.SoundDescription, new AsyncRelayCommand(OpenSoundAsync)),
            new(FixText.Problems.Printer, FixText.Problems.PrinterDescription, null),
            new(FixText.Problems.Internet, FixText.Problems.InternetDescription, null),
            new(FixText.Problems.Camera, FixText.Problems.CameraDescription, null),
        ];
    }

    public string ProductName => AppInfo.ProductName;

    public string Tagline => FixText.Tagline;

    public string VersionText => $"Version {AppInfo.Version}";

    public bool IsDryRun { get; }

    public IReadOnlyList<ProblemViewModel> Problems { get; }

    public SoundViewModel Sound { get; }

    /// <summary>The problem's screen, or null for the list of problems.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPicking))]
    private object? _page;

    public bool IsPicking => Page is null;

    private async Task OpenSoundAsync()
    {
        _log.Info("The person chose: no sound.");
        Page = Sound;
        await Sound.LoadAsync();
    }

    [RelayCommand]
    private void Back()
    {
        if (Page is SoundViewModel { IsBusy: true })
        {
            return;
        }

        Page = null;
    }

    [RelayCommand]
    private void OpenWebsite() => _shell.OpenWebsite(WebsiteAddress);

    [RelayCommand]
    private void ViewLog()
    {
        _log.Info("The person opened the log.");
        if (File.Exists(_log.CurrentLogFile))
        {
            _shell.OpenFile(_log.CurrentLogFile);
        }
        else
        {
            _shell.OpenFolder(_log.LogDirectory);
        }
    }
}
