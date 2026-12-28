using System.IO;
using AMFixIt.Core.Configuration;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Licensing;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Platform;
using AMFixIt.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AMFixIt.ViewModels;

/// <summary>One of the tiles on the first screen.</summary>
public sealed class ProblemTileViewModel(string title, string description, IAsyncRelayCommand? open, Func<bool>? locked = null) : ObservableObject
{
    public string Title { get; } = title;

    public string Description { get; } = description;

    /// <summary>Problems that aren't built yet are shown, but can't be opened.</summary>
    public bool IsReady => open is not null;

    /// <summary>A Pro screen in the free version. It still opens the licence window when clicked.</summary>
    public bool IsLocked => locked?.Invoke() == true;

    public string ReadyText => !IsReady ? FixText.NotReady : IsLocked ? FixText.ProScreen : "";

    public bool ShowsReadyText => ReadyText.Length > 0;

    public IAsyncRelayCommand Open { get; } = open ?? new AsyncRelayCommand(() => Task.CompletedTask, () => false);

    public void LicenceChanged()
    {
        OnPropertyChanged(nameof(IsLocked));
        OnPropertyChanged(nameof(ReadyText));
        OnPropertyChanged(nameof(ShowsReadyText));
    }
}

/// <summary>A problem's place on the first screen. Null screen means it isn't built yet. A Pro screen needs Pro to open.</summary>
public sealed record ProblemChoice(string Title, string Description, ProblemViewModel? Screen, bool ProOnly = false);

public sealed partial class MainViewModel : ObservableObject
{
    public const string WebsiteAddress = "https://www.amsoftware.uk";

    private readonly IAppLog _log;
    private readonly IShell _shell;
    private readonly LicenceManager? _licence;
    private readonly IDialogService? _dialogs;
    private readonly AppSettings _settings;

    /// <param name="licence">Left out in tests that aren't about the licence: the header then says nothing about it.</param>
    public MainViewModel(IAppLog log, IShell shell, AppOptions options, IReadOnlyList<ProblemChoice> problems,
        LicenceManager? licence = null, IDialogService? dialogs = null, AppSettings? settings = null, HistoryViewModel? history = null)
    {
        _history = history;
        _log = log;
        _shell = shell;
        _licence = licence;
        _dialogs = dialogs;
        _settings = settings ?? new AppSettings();
        _screens = problems.Select(p => p.Screen).OfType<ProblemViewModel>().ToList();
        IsDryRun = options.DryRun;
        Problems = problems
            .Select(p => new ProblemTileViewModel(p.Title, p.Description,
                p.Screen is { } screen ? new AsyncRelayCommand(() => p.ProOnly && IsLockedOut ? ShowProAsync(p.Title) : OpenAsync(screen)) : null,
                p.ProOnly ? () => IsLockedOut : null))
            .ToList();
    }

    public string ProductName => AppInfo.ProductName;

    public string Tagline => FixText.Tagline;

    public string VersionText => $"Version {AppInfo.Version}";

    public bool IsDryRun { get; }

    public IReadOnlyList<ProblemTileViewModel> Problems { get; }

    private readonly IReadOnlyList<ProblemViewModel> _screens;
    private readonly HistoryViewModel? _history;

    public bool HasHistory => _history is not null;

    public string HistoryText => IsPro ? FixText.History : $"{FixText.History} (Pro)";

    [RelayCommand]
    private void OpenHistory()
    {
        if (_history is null)
        {
            return;
        }

        if (!IsPro)
        {
            _log.Info("The person clicked Past fixes, which needs Pro.");
            _dialogs?.ShowLicence();
            return;
        }

        _dialogs?.ShowHistory(_history);
    }

    public bool HasLicence => _licence is not null;

    /// <summary>"Free version" or "Pro", shown in the header.</summary>
    public string LicenceStatusText => _licence is null ? "" : LicenceText.Badge(_licence.Current);

    public bool IsPro => _licence?.Current.IsPro == true;

    public bool CanGetPro => HasLicence && !IsPro && _settings.HasCheckoutUrl;

    /// <summary>Pro screens are locked only in the free version. Test mode and tests without a licence open them.</summary>
    private bool IsLockedOut => _licence is not null && !IsPro && !IsDryRun;

    private Task ShowProAsync(string title)
    {
        _log.Info($"The person chose {title}, which needs Pro.");
        _dialogs?.ShowLicence();
        return Task.CompletedTask;
    }

    /// <summary>Call once the window is ready, so the header and the Fix buttons follow the licence.</summary>
    public void FollowLicence()
    {
        if (_licence is null)
        {
            return;
        }

        // The background licence check can change it from another thread, and the Fix buttons must change on the window's.
        var window = SynchronizationContext.Current;
        _licence.Changed += () =>
        {
            if (window is not null && SynchronizationContext.Current != window)
            {
                window.Post(_ => Follow(), null);
                return;
            }

            Follow();
        };

        void Follow()
        {
            OnPropertyChanged(nameof(LicenceStatusText));
            OnPropertyChanged(nameof(IsPro));
            OnPropertyChanged(nameof(CanGetPro));
            OnPropertyChanged(nameof(HistoryText));
            foreach (var tile in Problems)
            {
                tile.LicenceChanged();
            }

            foreach (var screen in _screens)
            {
                screen.ProChanged();
            }
        }
    }

    [RelayCommand]
    private void EnterLicenceKey()
    {
        _log.Info("The person opened the licence window.");
        _dialogs?.ShowLicence();
    }

    [RelayCommand]
    private void GetPro()
    {
        if (_settings is { HasCheckoutUrl: true, CheckoutUrl: { } address })
        {
            _log.Info("The person opened the Pro checkout page.");
            _shell.OpenWebsite(address.Trim());
        }
    }

    /// <summary>Checks the licence online if it's due, in the background so the window isn't held up.</summary>
    public Task CheckLicenceInBackground() => _licence is null ? Task.CompletedTask : Task.Run(async () =>
    {
        try
        {
            await _licence.CheckIfDueAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _log.Warning("The licence check didn't finish.", ex);
        }
    });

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
