using System.Text.Json.Serialization;
using AMFixIt.Core.Sound;

namespace AMFixIt.Core.Printing;

/// <summary>How the PC reaches a printer.</summary>
public enum PrinterConnection
{
    /// <summary>A USB or other cable.</summary>
    Cable,

    /// <summary>Wi-Fi or a network cable, by the printer's network address.</summary>
    Network,

    /// <summary>Found on the network by Windows itself (WSD). Its address isn't known, so it can't be tried.</summary>
    FoundByWindows,

    /// <summary>Shared from another PC.</summary>
    Shared,

    /// <summary>Not a real printer, such as Microsoft Print to PDF.</summary>
    None,

    Other,
}

/// <summary>What the printer itself is reporting, from Windows' list of printer errors.</summary>
public enum PrinterError
{
    None,
    LowPaper,
    NoPaper,
    LowInk,
    NoInk,
    DoorOpen,
    Jammed,
    NeedsService,
    OutputFull,
    Other,
}

/// <summary>One printer as Windows lists it.</summary>
/// <param name="Port">Windows' name for how it's connected, such as USB001 or WSD-1234. Not shown to the person.</param>
public sealed record Printer(string Name, string Port, bool IsDefault)
{
    public string Driver { get; init; } = "";

    /// <summary>"Use printer offline" is ticked.</summary>
    public bool Offline { get; init; }

    public bool Paused { get; init; }

    public PrinterError Error { get; init; }

    /// <summary>Windows knows its network address.</summary>
    public bool HasNetworkAddress { get; init; }

    /// <summary>Whether it answered on the network just now. Null if it wasn't tried.</summary>
    public bool? Answers { get; init; }

    /// <summary>Documents waiting to print.</summary>
    public int Waiting { get; init; }

    /// <summary>Documents that are in error, or have waited more than ten minutes.</summary>
    public int Stuck { get; init; }

    [JsonIgnore]
    public bool IsVirtual => PrinterKinds.IsVirtual(Name, Port);

    [JsonIgnore]
    public PrinterConnection Connection => PrinterKinds.ConnectionOf(this);
}

/// <summary>Everything the printer checks look at, and what goes into a support file.</summary>
public sealed record PrinterState(IReadOnlyList<Printer> Printers, ServiceState Service)
{
    /// <summary>Windows didn't answer when asked for its printers, so an empty list doesn't mean there are none.</summary>
    public bool PrintersUnknown { get; init; }

    [JsonIgnore]
    public Printer? Default => Printers.FirstOrDefault(p => p.IsDefault);

    [JsonIgnore]
    public IEnumerable<Printer> Real => Printers.Where(p => !p.IsVirtual);
}

/// <summary>Reads and changes Windows' printers. Behind an interface so the checks can be tested without a printer.</summary>
public interface IPrinterSystem
{
    Task<PrinterState> ReadAsync(CancellationToken stop = default);

    /// <summary>Makes it the printer documents go to, for the signed-in person.</summary>
    bool ChoosePrinter(string name);

    /// <summary>Asks the printer to print Windows' own test page.</summary>
    bool PrintTestPage(string name);
}

public static class PrinterKinds
{
    // Printers that make a file or send somewhere else instead of printing on paper.
    private static readonly string[] VirtualPorts = ["PORTPROMPT:", "NUL:", "SHRFAX:", "XPSPORT:", "FILE:"];
    private static readonly string[] VirtualNames = ["Microsoft Print to PDF", "Microsoft XPS Document Writer", "OneNote", "Fax", "Adobe PDF", "Send To OneNote"];

    public static bool IsVirtual(string name, string port) =>
        VirtualPorts.Any(p => port.Equals(p, StringComparison.OrdinalIgnoreCase)) ||
        VirtualNames.Any(n => name.StartsWith(n, StringComparison.OrdinalIgnoreCase)) ||
        port.StartsWith("nul", StringComparison.OrdinalIgnoreCase);

    public static PrinterConnection ConnectionOf(Printer printer) => printer switch
    {
        { IsVirtual: true } => PrinterConnection.None,
        { Name: var name } when name.StartsWith(@"\\", StringComparison.Ordinal) => PrinterConnection.Shared,
        { HasNetworkAddress: true } => PrinterConnection.Network,
        { Port: var port } when port.StartsWith("WSD", StringComparison.OrdinalIgnoreCase) => PrinterConnection.FoundByWindows,
        { Port: var port } when port.StartsWith("USB", StringComparison.OrdinalIgnoreCase) || port.StartsWith("LPT", StringComparison.OrdinalIgnoreCase) => PrinterConnection.Cable,
        _ => PrinterConnection.Other,
    };

    /// <summary>A document waiting longer than this, with the printer not printing it, counts as stuck.</summary>
    public static readonly TimeSpan StuckAfter = TimeSpan.FromMinutes(10);

    /// <summary>A document Windows says has gone wrong, or one that has waited a long time without printing.</summary>
    public static bool IsStuck(long status, TimeSpan? waited)
    {
        const long Error = 0x2, Printing = 0x10, Blocked = 0x200, NeedsSomeone = 0x400, Deleting = 0x4;
        if ((status & Deleting) != 0)
        {
            return false;
        }

        return (status & (Error | Blocked | NeedsSomeone)) != 0 || (waited > StuckAfter && (status & Printing) == 0);
    }

    public static PrinterError ErrorOf(long detected) => detected switch
    {
        // 0 is unknown, 2 is no error and 9 is offline, which the printer's own status already covers.
        0 or 2 or 9 => PrinterError.None,
        3 => PrinterError.LowPaper,
        4 => PrinterError.NoPaper,
        5 => PrinterError.LowInk,
        6 => PrinterError.NoInk,
        7 => PrinterError.DoorOpen,
        8 => PrinterError.Jammed,
        10 => PrinterError.NeedsService,
        11 => PrinterError.OutputFull,
        _ => PrinterError.Other,
    };
}
