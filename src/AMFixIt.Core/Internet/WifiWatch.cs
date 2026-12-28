using System.Text;

namespace AMFixIt.Core.Internet;

/// <summary>What one look at the connection found.</summary>
public enum WatchResult
{
    Works,

    /// <summary>Connected to the router, but the internet didn't answer.</summary>
    NoInternet,

    /// <summary>Not connected to anything.</summary>
    NoConnection,
}

public sealed record WatchSample(DateTimeOffset At, WatchResult Result, int? Bars)
{
    public static WatchSample From(NetState state, DateTimeOffset at) => new(at,
        state.InUse is null ? WatchResult.NoConnection : state.Internet == InternetResult.Works ? WatchResult.Works : WatchResult.NoInternet,
        state.SignalBars);
}

/// <summary>A stretch of time when the internet didn't work.</summary>
public sealed record DropOut(DateTimeOffset From, DateTimeOffset To, WatchResult Result)
{
    public TimeSpan Length => To - From;
}

/// <summary>
/// Watches the connection while the app is open, a look every 30 seconds, to catch drop-outs that are gone by the time
/// anyone checks. Kept in memory only: closing the window ends it, unless the report is saved.
/// </summary>
public sealed class WifiWatch
{
    public static readonly TimeSpan Every = TimeSpan.FromSeconds(30);

    /// <summary>A day of looks every 30 seconds. Older ones are dropped.</summary>
    public const int Keep = 2880;

    private readonly List<WatchSample> _samples = [];

    public IReadOnlyList<WatchSample> Samples => _samples;

    public void Add(WatchSample sample)
    {
        _samples.Add(sample);
        if (_samples.Count > Keep)
        {
            _samples.RemoveAt(0);
        }
    }

    /// <summary>Each run of looks that didn't work, from the first of them until the next one that did (or the last look).</summary>
    public IReadOnlyList<DropOut> DropOuts()
    {
        var found = new List<DropOut>();
        DateTimeOffset? start = null;
        var worst = WatchResult.NoInternet;
        foreach (var sample in _samples)
        {
            if (sample.Result == WatchResult.Works)
            {
                if (start is { } from)
                {
                    found.Add(new DropOut(from, sample.At, worst));
                    start = null;
                }

                continue;
            }

            if (start is null)
            {
                start = sample.At;
                worst = sample.Result;
            }
            else if (sample.Result == WatchResult.NoConnection)
            {
                worst = WatchResult.NoConnection;
            }
        }

        if (start is { } open)
        {
            found.Add(new DropOut(open, _samples[^1].At, worst));
        }

        return found;
    }

    public TimeSpan Watched => _samples.Count < 2 ? TimeSpan.Zero : _samples[^1].At - _samples[0].At;

    public string Summary()
    {
        if (_samples.Count == 0)
        {
            return WatchText.NotYet;
        }

        var drops = DropOuts();
        var watched = WatchText.Length(Watched);
        if (drops.Count == 0)
        {
            return WatchText.NoDrops(watched);
        }

        var lost = drops.Count(d => d.Result == WatchResult.NoConnection);
        return WatchText.Drops(drops.Count, watched, lost == drops.Count, lost == 0);
    }

    public string Advice()
    {
        var drops = DropOuts();
        if (drops.Count == 0)
        {
            return _samples.Count == 0 ? "" : WatchText.AllGoodAdvice;
        }

        // Dropping off the network altogether points at the Wi-Fi itself; staying on the network but losing the internet
        // points at the router or the internet provider.
        if (drops.All(d => d.Result == WatchResult.NoConnection))
        {
            var weak = _samples.Where(s => s.Bars is not null).ToList();
            return weak.Count > 0 && weak.Average(s => s.Bars!.Value) < 2.5 ? WatchText.WeakAdvice : WatchText.WifiAdvice;
        }

        return drops.All(d => d.Result == WatchResult.NoInternet) ? WatchText.ProviderAdvice : WatchText.MixedAdvice;
    }

    /// <summary>A plain text report for the person or their internet provider. Times are in the PC's own time zone.</summary>
    public string Report(string version, string windows, DateTimeOffset saved, TimeZoneInfo? zone = null)
    {
        zone ??= TimeZoneInfo.Local;
        string Local(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, zone).ToString("ddd d MMM HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
        var text = new StringBuilder();
        text.AppendLine(WatchText.ReportHeading);
        text.AppendLine($"AM Fix It {version}, {windows}. Saved {Local(saved)}.");
        text.AppendLine();
        text.AppendLine(Summary());
        if (Advice() is { Length: > 0 } advice)
        {
            text.AppendLine(advice);
        }

        if (_samples.Count > 0)
        {
            text.AppendLine();
            text.AppendLine($"Watched from {Local(_samples[0].At)} to {Local(_samples[^1].At)}, a look every {Every.TotalSeconds:0} seconds.");
        }

        var drops = DropOuts();
        if (drops.Count > 0)
        {
            text.AppendLine();
            text.AppendLine(WatchText.DropsHeading);
            foreach (var drop in drops)
            {
                text.AppendLine($"- {Local(drop.From)}, for {WatchText.Length(drop.Length)}: {WatchText.What(drop.Result)}");
            }
        }

        return text.ToString();
    }

    public static string FileName(DateTimeOffset at) => $"AM Fix It Wi-Fi watch {at:yyyy-MM-dd HHmm}.txt";
}

/// <summary>Everything the Wi-Fi watch says.</summary>
public static class WatchText
{
    public const string Button = "Watch the Wi-Fi";

    public const string Title = "Wi-Fi watch";

    public const string Intro =
        "AM Fix It looks at the connection every 30 seconds while this window is open, to catch drop-outs that are gone by the time you check. " +
        "Leave it open while you use the PC. Nothing is changed.";

    public const string NotYet = "Watching. The first look is on its way.";

    public static string NoDrops(string watched) => $"No drop-outs in {watched}.";

    public static string Drops(int count, string watched, bool allLost, bool noneLost) =>
        $"{(count == 1 ? "1 drop-out" : $"{count} drop-outs")} in {watched}. " +
        (allLost ? "Each time the PC lost the Wi-Fi itself." : noneLost ? "Each time the PC stayed on the Wi-Fi but the internet stopped." : "Some were the Wi-Fi itself, some the internet.");

    public const string AllGoodAdvice = "If the problem comes and goes, leave this open for longer.";

    public const string WeakAdvice = "The signal was weak most of the time. Moving closer to the router, or the router somewhere higher and more open, usually helps.";

    public const string WifiAdvice = "The PC lost the Wi-Fi with a good signal. Restarting the router and checking AM Update for a newer Wi-Fi driver are the next things to try.";

    public const string ProviderAdvice = "The Wi-Fi stayed connected, so the drop-outs were past the router. Restart the router, and if it carries on, send this report to your internet provider.";

    public const string MixedAdvice = "Restart the router first. If it carries on, save this report: it shows when each drop-out happened.";

    public const string ReportHeading = "AM Fix It Wi-Fi watch";

    public const string DropsHeading = "Drop-outs:";

    public const string Save = "Save report";

    public const string Saved = "Report saved.";

    public const string Stop = "Stop watching";

    public static string What(WatchResult result) => result switch
    {
        WatchResult.NoConnection => "not connected",
        WatchResult.NoInternet => "connected, but no internet",
        _ => "working",
    };

    public static string Length(TimeSpan length) => length.TotalMinutes < 1
        ? "under a minute"
        : length.TotalHours < 1
            ? Plural((int)length.TotalMinutes, "minute")
            : length.TotalHours < 48 ? $"{Plural((int)length.TotalHours, "hour")}{(length.Minutes > 0 ? $" {Plural(length.Minutes, "minute")}" : "")}" : Plural((int)length.TotalDays, "day");

    private static string Plural(int count, string word) => count == 1 ? $"1 {word}" : $"{count} {word}s";
}
