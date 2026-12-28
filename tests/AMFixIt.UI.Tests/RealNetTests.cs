using AMFixIt.Core.Fixing;
using AMFixIt.Core.Internet;
using AMFixIt.Core.Sound;
using AMFixIt.Core.Support;
using AMFixIt.Windows.Fixing;
using AMFixIt.Windows.Internet;
using Xunit.Abstractions;

namespace AMFixIt.UI.Tests;

/// <summary>
/// Talks to the real Windows on the build machine, which is on a network cable with no Wi-Fi. Only runs when
/// AMFIXIT_REAL is set: to "read" to only read, or to the path of a published AMFixIt.exe to also try the part with
/// permission. Asking the router for a new address isn't tried, as it could cut the build machine off.
/// </summary>
public class RealNetTests(ITestOutputHelper output)
{
    private static readonly string? Setting = Environment.GetEnvironmentVariable("AMFIXIT_REAL");

    private static string? Exe => Setting is { Length: > 0 } exe && exe != "read" ? exe : null;

    [Fact]
    public async Task Windows_answers_about_the_connection()
    {
        if (string.IsNullOrEmpty(Setting))
        {
            return;
        }

        var log = new MemoryLog();
        var state = await new WindowsNetSystem(log).ReadAsync();

        output.WriteLine(SupportFile.ForInternet(state, "test", Environment.OSVersion.VersionString, DateTimeOffset.Now).Write());
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));
        Assert.All(NetChecker.Check(state), f => output.WriteLine($"{f.Id}: {f.State}. {f.Detail}"));
        Assert.False(state.AdaptersUnknown, "Windows didn't list its network adapters.");

        // The build machine downloaded this code, so it has internet.
        Assert.NotNull(state.InUse);
        Assert.Equal(InternetResult.Works, state.Internet);
        Assert.True(state.NamesWork);
    }

    [Fact]
    public void Saved_website_addresses_can_be_forgotten_without_permission()
    {
        if (string.IsNullOrEmpty(Setting))
        {
            return;
        }

        Assert.True(new WindowsNetSystem(new MemoryLog()).ForgetSavedAddresses());
    }

    [Fact]
    public async Task The_part_with_permission_refuses_a_connection_that_is_not_there()
    {
        if (Exe is not { } exe)
        {
            return;
        }

        var log = new MemoryLog();
        var outcome = await new PermissionHelper(exe, log).RunAsync(new PermissionRequest(FixKind.RenewAddress, "{00000000-0000-0000-0000-000000000000}"));
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));

        Assert.Equal(FixOutcome.Failed, outcome);
        Assert.Contains(log.Lines, l => l.Contains("isn't on this PC", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_wifi_service_restarts_with_permission_where_there_is_one()
    {
        if (Exe is not { } exe)
        {
            return;
        }

        var log = new MemoryLog();
        if ((await new WindowsNetSystem(log).ReadAsync()).WifiService == ServiceState.Unknown)
        {
            output.WriteLine("This machine has no Wi-Fi service, so there's nothing to restart.");
            return;
        }

        var outcome = await new PermissionHelper(exe, log).RunAsync(new PermissionRequest(FixKind.RestartWifiService, null));
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));

        Assert.Equal(FixOutcome.Done, outcome);
    }
}
