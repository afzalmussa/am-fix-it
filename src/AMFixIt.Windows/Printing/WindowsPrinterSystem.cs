using System.Management;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Printing;
using AMFixIt.Core.Sound;

namespace AMFixIt.Windows.Printing;

/// <summary>
/// Reads Windows' printers through WMI and changes the default printer through Windows' printing functions. Documents
/// waiting to print are only counted: their names are never read.
/// </summary>
public sealed partial class WindowsPrinterSystem(IAppLog log, TimeProvider? clock = null) : IPrinterSystem
{
    public const string PrintService = "Spooler";

    private static readonly TimeSpan AnswerWait = TimeSpan.FromSeconds(3);

    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public async Task<PrinterState> ReadAsync(CancellationToken stop = default)
    {
        var service = ReadService();

        // With the print service stopped, asking for printers can hang until WMI gives up, and the answer is empty anyway.
        if (service == ServiceState.Stopped)
        {
            log.Info("Printers: the print service is stopped.");
            return new PrinterState([], service);
        }

        var printers = await Task.Run(ReadPrinters, stop).ConfigureAwait(false);
        if (printers is null)
        {
            return new PrinterState([], service) { PrintersUnknown = true };
        }

        // Only printers with an address can be tried. They're tried together, so a PC with several takes a few seconds at most.
        var addresses = await Task.Run(ReadAddresses, stop).ConfigureAwait(false);
        var tried = await Task.WhenAll(printers.Select(async p =>
            addresses.TryGetValue(p.Port, out var address) && !p.IsVirtual
                ? p with { HasNetworkAddress = true, Answers = await AnswersAsync(address.Host, address.Port, stop).ConfigureAwait(false) }
                : p with { HasNetworkAddress = addresses.ContainsKey(p.Port) })).ConfigureAwait(false);
        var state = new PrinterState(tried, service);
        log.Info($"Printers: {string.Join(", ", tried.Select(p => $"{(p.IsVirtual ? "file" : p.Connection.ToString())}{(p.IsDefault ? " default" : "")}" +
            $"{(p.Paused ? " paused" : "")}{(p.Offline ? " offline" : "")}{(p.Error != PrinterError.None ? $" {p.Error}" : "")}" +
            $"{(p.Answers == false ? " not answering" : "")} {p.Waiting} waiting {p.Stuck} stuck"))}, service {service}.");
        return state;
    }

    private List<Printer>? ReadPrinters()
    {
        try
        {
            var jobs = ReadJobs();
            using var search = new ManagementObjectSearcher(
                "SELECT Name, PortName, DriverName, Default, WorkOffline, ExtendedPrinterStatus, PrinterState, DetectedErrorState FROM Win32_Printer");
            var printers = new List<Printer>();
            foreach (var found in search.Get().Cast<ManagementObject>())
            {
                using (found)
                {
                    var name = found["Name"] as string ?? "";
                    jobs.TryGetValue(name, out var waiting);
                    printers.Add(new Printer(name, found["PortName"] as string ?? "", found["Default"] is true)
                    {
                        Driver = found["DriverName"] as string ?? "",
                        Offline = found["WorkOffline"] is true,

                        // ExtendedPrinterStatus 8 is paused. PrinterState is older but some drivers only fill that in: bit 1 is paused.
                        Paused = Number(found["ExtendedPrinterStatus"]) == 8 || (Number(found["PrinterState"]) & 1) == 1,
                        Error = PrinterKinds.ErrorOf(Number(found["DetectedErrorState"])),
                        Waiting = waiting.Waiting,
                        Stuck = waiting.Stuck,
                    });
                }
            }

            return printers;
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException)
        {
            log.Warning("Couldn't read the printers.", ex);
            return null;
        }
    }

    /// <summary>Counts each printer's documents. Win32_PrintJob names them "printer, job number".</summary>
    private Dictionary<string, (int Waiting, int Stuck)> ReadJobs()
    {
        var jobs = new Dictionary<string, (int Waiting, int Stuck)>(StringComparer.OrdinalIgnoreCase);
        try
        {
            // Document, the document's own name, is never asked for.
            using var search = new ManagementObjectSearcher("SELECT Name, StatusMask, TimeSubmitted FROM Win32_PrintJob");
            var now = _clock.GetUtcNow();
            foreach (var job in search.Get().Cast<ManagementObject>())
            {
                using (job)
                {
                    var name = job["Name"] as string ?? "";
                    var comma = name.LastIndexOf(", ", StringComparison.Ordinal);
                    var printer = comma > 0 ? name[..comma] : name;
                    var submitted = job["TimeSubmitted"] is string time ? ManagementDateTimeConverter.ToDateTime(time).ToUniversalTime() : (DateTime?)null;
                    var stuck = PrinterKinds.IsStuck(Number(job["StatusMask"]), submitted is { } at ? now - at : null);
                    var (waiting, stuckCount) = jobs.GetValueOrDefault(printer);
                    jobs[printer] = (waiting + 1, stuckCount + (stuck ? 1 : 0));
                }
            }
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException or ArgumentException)
        {
            log.Warning("Couldn't count the documents waiting to print.", ex);
        }

        return jobs;
    }

    /// <summary>The host and port of each printer that's reached by its network address, by Windows' name for the port.</summary>
    private Dictionary<string, (string Host, int Port)> ReadAddresses()
    {
        var addresses = new Dictionary<string, (string Host, int Port)>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var search = new ManagementObjectSearcher("SELECT Name, HostAddress, PortNumber, Protocol FROM Win32_TCPIPPrinterPort");
            foreach (var port in search.Get().Cast<ManagementObject>())
            {
                using (port)
                {
                    if (port["Name"] is string name && port["HostAddress"] is string host && host.Length > 0)
                    {
                        // Protocol 2 is LPR, which listens on 515 whatever PortNumber says.
                        var number = Number(port["Protocol"]) == 2 ? 515 : (int)Number(port["PortNumber"]);
                        addresses[name] = (host, number is > 0 and < 65536 ? number : 9100);
                    }
                }
            }
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException)
        {
            log.Warning("Couldn't read the printers' network addresses.", ex);
        }

        return addresses;
    }

    private static async Task<bool> AnswersAsync(string host, int port, CancellationToken stop)
    {
        using var client = new TcpClient();
        using var wait = CancellationTokenSource.CreateLinkedTokenSource(stop);
        wait.CancelAfter(AnswerWait);
        try
        {
            await client.ConnectAsync(host, port, wait.Token).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException && !stop.IsCancellationRequested)
        {
            return false;
        }
    }

    private static long Number(object? value) => value switch
    {
        null => 0,
        IConvertible number => number.ToInt64(null),
        _ => 0,
    };

    private ServiceState ReadService()
    {
        try
        {
            using var service = new ServiceController(PrintService);
            return service.Status == ServiceControllerStatus.Running ? ServiceState.Running : ServiceState.Stopped;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            log.Warning("Couldn't read whether the print service is running.", ex);
            return ServiceState.Unknown;
        }
    }

    public bool ChoosePrinter(string name)
    {
        if (SetDefaultPrinter(name))
        {
            log.Info("Chose the printer documents go to.");
            return true;
        }

        log.Warning($"Windows wouldn't choose the printer (error {Marshal.GetLastPInvokeError()}).");
        return false;
    }

    public bool PrintTestPage(string name)
    {
        try
        {
            // Matched by reading every printer's name, so a name with quotes in it can't change the query.
            using var search = new ManagementObjectSearcher("SELECT Name FROM Win32_Printer");
            foreach (var printer in search.Get().Cast<ManagementObject>())
            {
                using (printer)
                {
                    if (string.Equals(printer["Name"] as string, name, StringComparison.Ordinal))
                    {
                        var result = Number(printer.InvokeMethod("PrintTestPage", null));
                        log.Info($"Asked for a test page (result {result}).");
                        return result == 0;
                    }
                }
            }
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException)
        {
            log.Warning("Couldn't ask for a test page.", ex);
        }

        return false;
    }

    [LibraryImport("winspool.drv", EntryPoint = "SetDefaultPrinterW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetDefaultPrinter(string name);
}
