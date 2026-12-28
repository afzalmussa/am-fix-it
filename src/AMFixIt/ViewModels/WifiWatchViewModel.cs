using System.Collections.ObjectModel;
using System.IO;
using AMFixIt.Core.Configuration;
using AMFixIt.Core.Internet;
using AMFixIt.Core.Logging;
using AMFixIt.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AMFixIt.ViewModels;

/// <summary>The Wi-Fi watch window: a look at the connection every 30 seconds while it's open. It only reads.</summary>
public sealed partial class WifiWatchViewModel(INetSystem net, IDialogService dialogs, IAppLog log, Func<string> windows, TimeProvider? clock = null) : ObservableObject
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly WifiWatch _watch = new();
    private CancellationTokenSource? _stop;

    public string Title => WatchText.Title;

    public string Intro => WatchText.Intro;

    public string SummaryText => _watch.Summary();

    public string AdviceText => _watch.Advice();

    [ObservableProperty]
    private string _lastLookText = "";

    [ObservableProperty]
    private bool _isWatching;

    public ObservableCollection<string> DropOuts { get; } = [];

    public WifiWatch Watch => _watch;

    /// <summary>Looks straight away, then every 30 seconds until <see cref="Stop"/> or the window closes.</summary>
    public async Task StartAsync()
    {
        if (_stop is not null)
        {
            return;
        }

        _stop = new CancellationTokenSource();
        IsWatching = true;
        log.Info("Wi-Fi watch started.");
        var stop = _stop.Token;
        try
        {
            using var timer = new PeriodicTimer(WifiWatch.Every, _clock);
            do
            {
                await LookAsync(stop);
            }
            while (await timer.WaitForNextTickAsync(stop));
        }
        catch (OperationCanceledException)
        {
            // Stopped.
        }
    }

    public async Task LookAsync(CancellationToken stop = default)
    {
        WatchSample sample;
        try
        {
            sample = WatchSample.From(await net.ReadAsync(stop), _clock.GetUtcNow());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.Warning("The Wi-Fi watch couldn't look at the connection.", ex);
            return;
        }

        _watch.Add(sample);
        LastLookText = $"Last look {TimeZoneInfo.ConvertTime(sample.At, TimeZoneInfo.Local):HH:mm:ss}: {WatchText.What(sample.Result)}.";
        DropOuts.Clear();
        foreach (var drop in _watch.DropOuts().Reverse())
        {
            DropOuts.Add($"{TimeZoneInfo.ConvertTime(drop.From, TimeZoneInfo.Local):ddd HH:mm}, for {WatchText.Length(drop.Length)}: {WatchText.What(drop.Result)}");
        }

        OnPropertyChanged(nameof(SummaryText));
        OnPropertyChanged(nameof(AdviceText));
    }

    [RelayCommand]
    public void Stop()
    {
        if (_stop is null)
        {
            return;
        }

        _stop.Cancel();
        _stop.Dispose();
        _stop = null;
        IsWatching = false;
        log.Info($"Wi-Fi watch stopped after {_watch.Samples.Count} looks, {_watch.DropOuts().Count} drop-outs.");
    }

    [RelayCommand]
    private void SaveReport()
    {
        var now = _clock.GetUtcNow();
        if (dialogs.AskWhereToSave(WatchText.Save, WifiWatch.FileName(TimeZoneInfo.ConvertTime(now, TimeZoneInfo.Local))) is not { } path)
        {
            return;
        }

        try
        {
            File.WriteAllText(path, _watch.Report(AppInfo.Version, windows(), now));
            log.Info("Saved the Wi-Fi watch report.");
            dialogs.ShowMessage(WatchText.Title, WatchText.Saved);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.Error("Couldn't save the Wi-Fi watch report.", ex);
            dialogs.ShowMessage(WatchText.Title, "The report couldn't be saved there. Try another folder, such as Documents.");
        }
    }
}
