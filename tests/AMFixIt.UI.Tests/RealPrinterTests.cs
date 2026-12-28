using System.Management;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Printing;
using AMFixIt.Core.Sound;
using AMFixIt.Core.Support;
using AMFixIt.Windows.Fixing;
using AMFixIt.Windows.Printing;
using Xunit.Abstractions;

namespace AMFixIt.UI.Tests;

/// <summary>
/// Talks to the real Windows on the build machine, which has no real printer but always has Microsoft Print to PDF.
/// Only runs when AMFIXIT_REAL is set: to "read" to only read, or to the path of a published AMFixIt.exe to also pause
/// that printer, tick "Use printer offline" and stop the print service, then fix each through the part with permission.
/// </summary>
public class RealPrinterTests(ITestOutputHelper output)
{
    private const string Pdf = "Microsoft Print to PDF";

    private static readonly string? Setting = Environment.GetEnvironmentVariable("AMFIXIT_REAL");

    private static string? Exe => Setting is { Length: > 0 } exe && exe != "read" ? exe : null;

    [Fact]
    public async Task Windows_answers_about_printers()
    {
        if (string.IsNullOrEmpty(Setting))
        {
            return;
        }

        var log = new MemoryLog();
        var state = await new WindowsPrinterSystem(log).ReadAsync();

        output.WriteLine(SupportFile.ForPrinter(state, "test", Environment.OSVersion.VersionString, DateTimeOffset.Now).Write());
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));
        Assert.All(PrinterChecker.Check(state), f => output.WriteLine($"{f.Id}: {f.State}. {f.Detail}"));
        Assert.False(state.PrintersUnknown, "Windows didn't list its printers.");
    }

    [Fact]
    public async Task A_paused_printer_carries_on_with_permission()
    {
        if (Exe is not { } exe || !Change(p => p.InvokeMethod("Pause", null)))
        {
            return;
        }

        var log = new MemoryLog();
        Assert.True(Find(await new WindowsPrinterSystem(log).ReadAsync())?.Paused, "Pausing the printer didn't show.");

        var outcome = await new PermissionHelper(exe, log).RunAsync(new PermissionRequest(FixKind.ResumePrinter, Pdf));
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));

        Assert.Equal(FixOutcome.Done, outcome);
        Assert.False(Find(await new WindowsPrinterSystem(log).ReadAsync())?.Paused);
    }

    [Fact]
    public async Task Use_printer_offline_is_turned_off_with_permission()
    {
        if (Exe is not { } exe || !Change(p =>
        {
            p["WorkOffline"] = true;
            p.Put();
        }))
        {
            return;
        }

        var log = new MemoryLog();
        Assert.True(Find(await new WindowsPrinterSystem(log).ReadAsync())?.Offline, "Ticking offline didn't show.");

        var outcome = await new PermissionHelper(exe, log).RunAsync(new PermissionRequest(FixKind.UsePrinterOnline, Pdf));
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));

        Assert.Equal(FixOutcome.Done, outcome);
        Assert.False(Find(await new WindowsPrinterSystem(log).ReadAsync())?.Offline);
    }

    [Fact]
    public async Task The_print_queue_is_cleared_and_the_service_comes_back()
    {
        if (Exe is not { } exe)
        {
            return;
        }

        var log = new MemoryLog();
        var outcome = await new PermissionHelper(exe, log).RunAsync(new PermissionRequest(FixKind.ClearPrintQueue, null));
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));

        Assert.Equal(FixOutcome.Done, outcome);
        Assert.Contains(log.Lines, l => l.Contains("files of waiting documents", StringComparison.Ordinal));
        Assert.Equal(ServiceState.Running, (await new WindowsPrinterSystem(log).ReadAsync()).Service);
    }

    [Fact]
    public async Task A_stopped_print_service_is_found_and_restarted_with_permission()
    {
        if (Exe is not { } exe)
        {
            return;
        }

        using (var service = new System.ServiceProcess.ServiceController(WindowsPrinterSystem.PrintService))
        {
            service.Stop();
            service.WaitForStatus(System.ServiceProcess.ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30));
        }

        var log = new MemoryLog();
        var stopped = await new WindowsPrinterSystem(log).ReadAsync();
        Assert.Equal(FixKind.RestartPrintService, Assert.Single(PrinterChecker.Check(stopped)).Fix?.Kind);

        var outcome = await new PermissionHelper(exe, log).RunAsync(new PermissionRequest(FixKind.RestartPrintService, null));
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));

        Assert.Equal(FixOutcome.Done, outcome);
        Assert.Equal(ServiceState.Running, (await new WindowsPrinterSystem(log).ReadAsync()).Service);
    }

    [Fact]
    public async Task The_part_with_permission_refuses_a_printer_that_is_not_there()
    {
        if (Exe is not { } exe)
        {
            return;
        }

        var log = new MemoryLog();
        var outcome = await new PermissionHelper(exe, log).RunAsync(new PermissionRequest(FixKind.ResumePrinter, "Not a printer' OR Name LIKE '%"));
        output.WriteLine(string.Join(Environment.NewLine, log.Lines));

        Assert.Equal(FixOutcome.Failed, outcome);
        Assert.Contains(log.Lines, l => l.Contains("isn't on this PC", StringComparison.Ordinal));
    }

    private static Printer? Find(PrinterState state) => state.Printers.FirstOrDefault(p => p.Name == Pdf);

    /// <summary>Breaks the PDF printer on purpose, as the test machine runs with administrator rights.</summary>
    private bool Change(Action<ManagementObject> change)
    {
        using var search = new ManagementObjectSearcher("SELECT * FROM Win32_Printer");
        foreach (var printer in search.Get().Cast<ManagementObject>())
        {
            using (printer)
            {
                if (printer["Name"] as string == Pdf)
                {
                    change(printer);
                    return true;
                }
            }
        }

        output.WriteLine("This machine has no Microsoft Print to PDF, so there's nothing to try.");
        return false;
    }
}
