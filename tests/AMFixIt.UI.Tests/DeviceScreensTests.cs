using AMFixIt.Core.Configuration;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Internet;
using AMFixIt.ViewModels;
using Microsoft.Extensions.Time.Testing;

namespace AMFixIt.UI.Tests;

/// <summary>The Pro screens from phase 6, part 2: the microphone and Bluetooth tiles and the Wi-Fi watch.</summary>
public class DeviceScreensTests
{
    private static MainViewModel Make()
    {
        var log = new MemoryLog();
        var licence = new AMFixIt.Core.Licensing.LicenceManager(new ScriptedLicenceService(), new MemoryStore(), log, false);
        return new MainViewModel(log, new FakeShell(), AppOptions.Default,
        [
            new(FixText.Problems.Microphone, FixText.Problems.MicrophoneDescription, null, ProOnly: true),
            new(FixText.Problems.Bluetooth, FixText.Problems.BluetoothDescription, null, ProOnly: true),
        ], licence, new FakeDialogs(), new AppSettings());
    }

    [Fact]
    public void A_pro_tile_that_isn_t_built_still_says_not_ready()
    {
        Assert.All(Make().Problems, t => Assert.Equal(FixText.NotReady, t.ReadyText));
    }

    [Fact]
    public async Task A_pro_tile_in_the_free_version_opens_the_licence_window()
    {
        var log = new MemoryLog();
        var dialogs = new FakeDialogs();
        var licence = new AMFixIt.Core.Licensing.LicenceManager(new ScriptedLicenceService(), new MemoryStore(), log, false);
        var screen = Screens.Sound(FakeSoundSystem.Muted()).Screen;
        var main = new MainViewModel(log, new FakeShell(), AppOptions.Default, [new(FixText.Problems.Bluetooth, FixText.Problems.BluetoothDescription, screen, ProOnly: true)], licence, dialogs, new AppSettings());

        Assert.True(main.Problems[0].IsLocked);
        Assert.Equal(FixText.ProScreen, main.Problems[0].ReadyText);
        await main.Problems[0].Open.ExecuteAsync(null);

        Assert.Equal(1, dialogs.LicenceShown);
        Assert.Null(main.Page);
    }

    [Fact]
    public async Task Test_mode_opens_pro_tiles()
    {
        var log = new MemoryLog();
        var dialogs = new FakeDialogs();
        var licence = new AMFixIt.Core.Licensing.LicenceManager(new ScriptedLicenceService(), new MemoryStore(), log, false);
        var screen = Screens.Sound(FakeSoundSystem.Muted()).Screen;
        var main = new MainViewModel(log, new FakeShell(), AppOptions.Parse(["--dry-run"]), [new(FixText.Problems.Microphone, FixText.Problems.MicrophoneDescription, screen, ProOnly: true)], licence, dialogs, new AppSettings());

        Assert.False(main.Problems[0].IsLocked);
        await main.Problems[0].Open.ExecuteAsync(null);

        Assert.Equal(0, dialogs.LicenceShown);
        Assert.Same(screen, main.Page);
    }

    [Fact]
    public async Task The_wifi_watch_counts_a_drop_out_and_saves_a_report()
    {
        var wifi = new NetAdapter("1", "PCI\\1", "Wi-Fi", AdapterKind.WiFi) { Connected = true, HasRouter = true };
        var net = new FakeNetSystem(new NetState([wifi]) { Internet = InternetResult.Works });
        var dialogs = new FakeDialogs { SaveTo = Path.Combine(Path.GetTempPath(), "amfixit-ui-tests", Guid.NewGuid().ToString("N") + ".txt") };
        Directory.CreateDirectory(Path.GetDirectoryName(dialogs.SaveTo)!);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 28, 15, 0, 0, TimeSpan.Zero));
        var watch = new WifiWatchViewModel(net, dialogs, new MemoryLog(), () => "Windows 11", clock);

        await watch.LookAsync();
        clock.Advance(WifiWatch.Every);
        net.State = new NetState([wifi with { Connected = false }]);
        await watch.LookAsync();
        clock.Advance(WifiWatch.Every);
        net.State = new NetState([wifi]) { Internet = InternetResult.Works };
        await watch.LookAsync();

        Assert.Single(watch.DropOuts);
        Assert.StartsWith("1 drop-out", watch.SummaryText, StringComparison.Ordinal);
        watch.SaveReportCommand.Execute(null);
        Assert.Contains("not connected", File.ReadAllText(dialogs.SaveTo), StringComparison.Ordinal);
        Assert.Equal(WatchText.Saved, Assert.Single(dialogs.Shown));
    }

    [Fact]
    public void The_internet_screen_has_a_watch_button_only_when_given_one()
    {
        var opened = 0;
        var with = NetActions.Make(new FakeShell(), () => opened++);
        var without = NetActions.Make(new FakeShell());

        with.Single(a => a.Text == WatchText.Button).Run();
        Assert.Equal(1, opened);
        Assert.DoesNotContain(without, a => a.Text == WatchText.Button);
    }
}
