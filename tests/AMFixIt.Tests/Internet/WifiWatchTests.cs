using AMFixIt.Core.Internet;

namespace AMFixIt.Tests.Internet;

public class WifiWatchTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 28, 15, 0, 0, TimeSpan.Zero);

    private static WifiWatch Watch(params WatchResult[] looks)
    {
        var watch = new WifiWatch();
        for (var i = 0; i < looks.Length; i++)
        {
            watch.Add(new WatchSample(Start + (WifiWatch.Every * i), looks[i], 4));
        }

        return watch;
    }

    [Fact]
    public void No_drop_outs_says_so()
    {
        var watch = Watch(WatchResult.Works, WatchResult.Works, WatchResult.Works);

        Assert.Empty(watch.DropOuts());
        Assert.Equal("No drop-outs in 1 minute.", watch.Summary());
    }

    [Fact]
    public void A_drop_out_runs_from_the_first_bad_look_to_the_next_good_one()
    {
        var watch = Watch(WatchResult.Works, WatchResult.NoInternet, WatchResult.NoInternet, WatchResult.Works);

        var drop = Assert.Single(watch.DropOuts());
        Assert.Equal(Start + WifiWatch.Every, drop.From);
        Assert.Equal(TimeSpan.FromMinutes(1), drop.Length);
        Assert.Equal(WatchResult.NoInternet, drop.Result);
        Assert.Contains("internet provider", watch.Advice(), StringComparison.Ordinal);
    }

    [Fact]
    public void Losing_the_connection_counts_as_the_worse_kind()
    {
        var watch = Watch(WatchResult.NoInternet, WatchResult.NoConnection, WatchResult.Works, WatchResult.NoConnection);

        var drops = watch.DropOuts();
        Assert.Equal(2, drops.Count);
        Assert.All(drops, d => Assert.Equal(WatchResult.NoConnection, d.Result));
        Assert.Contains("lost the Wi-Fi itself", watch.Summary(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_weak_signal_is_named_as_the_likely_cause()
    {
        var watch = new WifiWatch();
        watch.Add(new WatchSample(Start, WatchResult.Works, 1));
        watch.Add(new WatchSample(Start + WifiWatch.Every, WatchResult.NoConnection, null));
        watch.Add(new WatchSample(Start + (WifiWatch.Every * 2), WatchResult.Works, 2));

        Assert.Contains("signal was weak", watch.Advice(), StringComparison.Ordinal);
    }

    [Fact]
    public void Only_a_day_of_looks_is_kept()
    {
        var watch = Watch(Enumerable.Repeat(WatchResult.Works, WifiWatch.Keep + 5).ToArray());

        Assert.Equal(WifiWatch.Keep, watch.Samples.Count);
    }

    [Fact]
    public void A_sample_comes_from_what_the_internet_checks_read()
    {
        var wifi = new NetAdapter("1", "PCI\\1", "Wi-Fi", AdapterKind.WiFi) { Connected = true, HasRouter = true };

        Assert.Equal(WatchResult.Works, WatchSample.From(new NetState([wifi]) { Internet = InternetResult.Works }, Start).Result);
        Assert.Equal(WatchResult.NoInternet, WatchSample.From(new NetState([wifi]) { Internet = InternetResult.NoAnswer }, Start).Result);
        Assert.Equal(WatchResult.NoConnection, WatchSample.From(new NetState([wifi with { Connected = false }]), Start).Result);
    }

    [Fact]
    public void The_report_lists_each_drop_out_in_local_time()
    {
        var watch = Watch(WatchResult.Works, WatchResult.NoConnection, WatchResult.Works);

        var report = watch.Report("0.6.0", "Windows 11", Start + TimeSpan.FromMinutes(2), TimeZoneInfo.Utc);

        Assert.Contains("Mon 28 Dec 15:00:30, for under a minute: not connected", report, StringComparison.Ordinal);
        Assert.StartsWith(WatchText.ReportHeading, report, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0.5, "under a minute")]
    [InlineData(1, "1 minute")]
    [InlineData(59, "59 minutes")]
    [InlineData(61, "1 hour 1 minute")]
    [InlineData(180, "3 hours")]
    [InlineData(4320, "3 days")]
    public void Lengths_read_naturally(double minutes, string expected) => Assert.Equal(expected, WatchText.Length(TimeSpan.FromMinutes(minutes)));
}
