using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Support;

namespace AMFixIt.Core.Printing;

/// <summary>"Printer won't print": reads Windows' printers, checks them, and makes and undoes the printer fixes.</summary>
public sealed class PrinterProblem(IPrinterSystem printers, PrinterFixes fixes, IAppLog log) : IProblem
{
    private PrinterState? _state;

    public string Name => SupportFile.PrinterProblem;

    public string Heading => PrinterText.Heading;

    public string CheckingText => PrinterText.Checking;

    public string CouldntReadText => PrinterText.CouldntRead;

    /// <summary>The printer a test page goes to: the one the checks looked at.</summary>
    public string? TestPrinter => _state is { } state
        ? state.Default is { IsVirtual: false } current ? current.Name : state.Real.Count() == 1 ? state.Real.First().Name : null
        : null;

    public async Task<IReadOnlyList<Finding>> CheckAsync(CancellationToken stop = default)
    {
        _state = null;
        var state = await printers.ReadAsync(stop).ConfigureAwait(false);
        _state = state;
        var found = PrinterChecker.Check(state);
        log.Info($"Printers checked: {string.Join(", ", found.Select(f => $"{f.Id} {f.State}"))}.");
        return found;
    }

    public string Summary(IReadOnlyList<Finding> found) => FixText.Summary(found, PrinterText.TryIt);

    public Task<FixResult> ApplyAsync(FixOffer fix, CancellationToken stop = default) =>
        _state is { } state ? fixes.ApplyAsync(fix, state, stop) : Task.FromResult(FixResult.Failed);

    public bool Owns(UndoStep step) => step.Kind == FixKind.ChoosePrinter;

    public Task<bool> UndoAsync(UndoStep step) => fixes.UndoAsync(step);

    public string? SupportDetails(string version, string windows, DateTimeOffset saved) =>
        _state is { } state ? SupportFile.ForPrinter(state, version, windows, saved).Write() : null;
}
