using System.IO;
using AMFixIt.Core.Configuration;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AMFixIt.ViewModels;

/// <summary>One of the tiles on the first screen.</summary>
public sealed class ProblemTileViewModel(string title, string description, IAsyncRelayCommand? open)
{
    public string Title { get; } = title;

    public string Description { get; } = description;

    /// <summary>Problems that aren't built yet are shown, but can't be opened.</summary>
    public bool IsReady => open is not null;

    public string ReadyText => IsReady ? "" : FixText.NotReady;

    public IAsyncRelayCommand Open { get; } = open ?? new AsyncRelayCommand(() => Task.CompletedTask, () => false);
}

/// <summary>A problem's place on the first screen. Null screen means it isn't built yet.</summary>
public sealed record ProblemChoice(string Title, string Description, ProblemViewModel? Screen);

public sealed partial class MainViewModel : ObservableObject
{
    public const string WebsiteAddress = "https://www.amsoftware.uk";

    private readonly IAppLog _log;
    private readonly IShell _shell;

    public MainViewModel(IAppLog log, IShell shell, AppOptions options, IReadOnlyList<ProblemChoice> problems)
    {
        _log = log;
        _shell = shell;
        IsDryRun = options.DryRun;
        Problems = problems
            .Select(p => new ProblemTileViewModel(p.Title, p.Description, p.Screen is { } screen ? new AsyncRelayCommand(() => OpenAsync(screen)) : null))
            .ToList();
    }

    public string ProductName => AppInfo.ProductName;

    public string Tagline => FixText.Tagline;

    public string VersionText => $"Version {AppInfo.Version}";

    public bool IsDryRun { get; }

    public IReadOnlyList<ProblemTileViewModel> Problems { get; }

    /// <summary>The problem's screen, or null for the list of problems.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPicking))]
    private ProblemViewModel? _page;

    public bool IsPicking => Page is null;

    private async Task OpenAsync(ProblemViewModel screen)
    {
        _log.Info($"The person chose: {screen.Name}.");
        Page = screen;
        await screen.LoadAsync();
    }

    [RelayCommand]
    private void Back()
    {
        if (Page is { IsBusy: true })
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
