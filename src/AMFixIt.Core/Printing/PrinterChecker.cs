using AMFixIt.Core.Fixing;
using AMFixIt.Core.Sound;

namespace AMFixIt.Core.Printing;

/// <summary>
/// Decides why a printer won't print, from what Windows said. No Windows calls here, so every case can be tested from a
/// recorded state. Only the printer documents go to is looked at closely, because that's the one that isn't printing.
/// </summary>
public static class PrinterChecker
{
    public const string ServiceId = "printer.service";
    public const string PrintersId = "printer.list";
    public const string DefaultId = "printer.default";
    public const string ReadyId = "printer.ready";
    public const string PausedId = "printer.paused";
    public const string OfflineId = "printer.offline";
    public const string ErrorId = "printer.error";
    public const string NetworkId = "printer.network";
    public const string StuckId = "printer.stuck";

    public static IReadOnlyList<Finding> Check(PrinterState state)
    {
        var found = new List<Finding> { Service(state) };

        // Without the print service Windows can't list printers, so anything more would be guessing.
        if (state.Service == ServiceState.Stopped)
        {
            return found;
        }

        if (state.PrintersUnknown)
        {
            found.Add(new Finding(PrintersId, CheckState.CantTell, PrinterText.PrintersTitle, PrinterText.PrintersUnknown));
            return found;
        }

        var real = state.Real.ToList();
        if (real.Count == 0)
        {
            found.Add(new Finding(PrintersId, CheckState.Problem, PrinterText.NoPrinterTitle, PrinterText.NoPrinter, HandOff: PrinterText.NoPrinterHandOff));
            return found;
        }

        found.Add(new Finding(PrintersId, CheckState.Fine, PrinterText.PrintersTitle, PrinterText.PrintersFine(real.Count)));
        found.Add(Default(state, real));

        // The one documents go to, or the only real one when that's a file printer.
        if ((state.Default is { IsVirtual: false } current ? current : real.Count == 1 ? real[0] : null) is { } printer)
        {
            found.AddRange(Printer(printer));
        }

        return found;
    }

    private static Finding Service(PrinterState state) => state.Service switch
    {
        ServiceState.Running => new Finding(ServiceId, CheckState.Fine, PrinterText.ServiceTitle, PrinterText.ServiceRunning),
        ServiceState.Stopped => new Finding(ServiceId, CheckState.Problem, PrinterText.ServiceTitle, PrinterText.ServiceStopped,
            new FixOffer(FixKind.RestartPrintService, null, PrinterText.ServiceFix, PrinterText.ServiceWhatChanges, NeedsPermission: true)),
        _ => new Finding(ServiceId, CheckState.CantTell, PrinterText.ServiceTitle, PrinterText.ServiceUnknown),
    };

    private static Finding Default(PrinterState state, List<Printer> real)
    {
        var best = Best(real);
        return state.Default switch
        {
            null => new Finding(DefaultId, CheckState.Problem, PrinterText.DefaultTitle, PrinterText.NoDefault, Choose(best)),

            // Print to PDF as the default is the commonest "nothing happens when I print". It may be on purpose.
            { IsVirtual: true } current => new Finding(DefaultId, CheckState.WorthALook, PrinterText.DefaultTitle, PrinterText.GoingToFile(current.Name, best.Name), Choose(best)),
            var current => new Finding(DefaultId, CheckState.Fine, PrinterText.DefaultTitle, PrinterText.DefaultFine(current.Name)),
        };
    }

    private static FixOffer Choose(Printer printer) =>
        new(FixKind.ChoosePrinter, printer.Name, PrinterText.ChooseFix(printer.Name), PrinterText.ChooseWhatChanges(printer.Name));

    private static IEnumerable<Finding> Printer(Printer printer)
    {
        var name = printer.Name;
        var anything = false;
        if (printer.Paused)
        {
            anything = true;
            yield return new Finding(PausedId, CheckState.Problem, PrinterText.PausedTitle(name), PrinterText.Paused,
                new FixOffer(FixKind.ResumePrinter, name, PrinterText.ResumeFix, PrinterText.ResumeWhatChanges(name), NeedsPermission: true));
        }

        if (printer.Offline)
        {
            anything = true;
            yield return new Finding(OfflineId, CheckState.Problem, PrinterText.OfflineTitle(name), PrinterText.Offline,
                new FixOffer(FixKind.UsePrinterOnline, name, PrinterText.OnlineFix, PrinterText.OnlineWhatChanges(name), NeedsPermission: true));
        }

        if (printer.Error != PrinterError.None)
        {
            anything = true;
            var low = printer.Error is PrinterError.LowPaper or PrinterError.LowInk;
            yield return new Finding(ErrorId, low ? CheckState.WorthALook : CheckState.Problem, PrinterText.ErrorTitle(name), PrinterText.Error(printer.Error),
                HandOff: PrinterText.ErrorHandOff(printer.Error));
        }

        if (printer.Answers == false)
        {
            anything = true;
            yield return new Finding(NetworkId, CheckState.Problem, PrinterText.NotAnsweringTitle(name), PrinterText.NotAnswering, HandOff: PrinterText.NotAnsweringHandOff);
        }

        if (printer.Stuck > 0)
        {
            anything = true;
            yield return new Finding(StuckId, CheckState.Problem, PrinterText.StuckTitle(name), PrinterText.Stuck(printer.Stuck),
                new FixOffer(FixKind.ClearPrintQueue, null, PrinterText.ClearFix, PrinterText.ClearWhatChanges, NeedsPermission: true));
        }

        if (!anything)
        {
            yield return printer.Connection == PrinterConnection.FoundByWindows
                ? new Finding(ReadyId, CheckState.CantTell, PrinterText.ReadyTitle(name), PrinterText.FoundByWindows)
                : new Finding(ReadyId, CheckState.Fine, PrinterText.ReadyTitle(name), PrinterText.Ready);
        }
    }

    /// <summary>The printer the person most likely means: one with documents waiting, then one that's connected directly.</summary>
    internal static Printer Best(IReadOnlyList<Printer> real) =>
        real.OrderByDescending(p => p.Waiting > 0)
            .ThenBy(p => p.Connection switch
            {
                PrinterConnection.Cable => 0,
                PrinterConnection.Network => 1,
                PrinterConnection.FoundByWindows => 2,
                PrinterConnection.Shared => 3,
                _ => 4,
            })
            .First();
}
