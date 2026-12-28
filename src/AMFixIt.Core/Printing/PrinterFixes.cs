using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;

namespace AMFixIt.Core.Printing;

/// <summary>
/// Makes one printer fix. Choosing a printer can be undone; the fixes that need permission can't, and say so before
/// they start. Whether it worked is decided by checking again.
/// </summary>
public sealed class PrinterFixes(IPrinterSystem printers, IPermissionHelper permission, IAppLog log, TimeProvider? clock = null, bool dryRun = false)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public async Task<FixResult> ApplyAsync(FixOffer fix, PrinterState before, CancellationToken stop = default)
    {
        log.Info($"Fixing: {fix.Kind} {fix.Target}.");
        if (dryRun)
        {
            log.Info("Test mode, so nothing was changed.");
            return new FixResult(FixOutcome.DryRun);
        }

        if (fix.NeedsPermission)
        {
            return new FixResult(await permission.RunAsync(new PermissionRequest(fix.Kind, fix.Target), stop).ConfigureAwait(false));
        }

        if (fix is not { Kind: FixKind.ChoosePrinter, Target: { } target })
        {
            return FixResult.Failed;
        }

        // Worked out before the change, from what the check saw.
        var undo = before.Default is { } previous && previous.Name != target
            ? new UndoStep(FixKind.ChoosePrinter, target, PrinterText.Moved(target, previous.Name), _clock.GetUtcNow()) { PreviousPrinter = previous.Name }
            : null;
        var done = await Task.Run(() => printers.ChoosePrinter(target), stop).ConfigureAwait(false);
        if (!done)
        {
            log.Warning("Windows didn't make the change.");
        }

        return done ? new FixResult(FixOutcome.Done, undo) : FixResult.Failed;
    }

    public async Task<bool> UndoAsync(UndoStep step)
    {
        log.Info($"Undoing: {step.Kind} {step.Target}.");
        if (dryRun)
        {
            log.Info("Test mode, so nothing was changed.");
            return true;
        }

        var done = step is { Kind: FixKind.ChoosePrinter, PreviousPrinter: { } previous } && await Task.Run(() => printers.ChoosePrinter(previous)).ConfigureAwait(false);
        if (!done)
        {
            log.Warning("Windows didn't put it back.");
        }

        return done;
    }
}
