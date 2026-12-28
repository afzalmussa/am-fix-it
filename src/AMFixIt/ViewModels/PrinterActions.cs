using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Platform;
using AMFixIt.Core.Printing;

namespace AMFixIt.ViewModels;

/// <summary>The extra buttons on the "Printer won't print" screen.</summary>
public static class PrinterActions
{
    public static IReadOnlyList<ProblemAction> Make(PrinterProblem problem, IPrinterSystem printers, IShell shell, IAppLog log) =>
    [
        new(PrinterText.TestPage, async () =>
        {
            if (problem.TestPrinter is not { } name)
            {
                return PrinterText.NoPrinterForTest;
            }

            var sent = await Task.Run(() => printers.PrintTestPage(name));
            log.Info($"Test page {(sent ? "sent" : "not sent")}.");
            return sent ? PrinterText.TestPageSent(name) : PrinterText.TestPageFailed;
        }),
        new(PrinterText.PrinterSettings, () =>
        {
            shell.OpenSettings(PrinterText.PrinterSettingsAddress);
            return Task.FromResult<string?>(null);
        }, IsLink: true),
    ];
}
