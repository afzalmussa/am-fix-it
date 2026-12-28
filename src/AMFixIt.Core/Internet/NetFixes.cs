using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;

namespace AMFixIt.Core.Internet;

/// <summary>Makes one Wi-Fi or internet fix. Whether it worked is decided by checking again.</summary>
public sealed class NetFixes(INetSystem net, IPermissionHelper permission, IAppLog log, TimeProvider? clock = null, bool dryRun = false)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public async Task<FixResult> ApplyAsync(FixOffer fix, CancellationToken stop = default)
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

        var (done, undo) = fix.Kind switch
        {
            FixKind.TurnOnWifi => (await net.SetWifiAsync(true).ConfigureAwait(false), new UndoStep(FixKind.TurnOnWifi, "wifi", NetText.WifiTurnedOn, _clock.GetUtcNow())),
            FixKind.TurnOffProxy => (await Task.Run(() => net.SetProxy(false), stop).ConfigureAwait(false), new UndoStep(FixKind.TurnOffProxy, "proxy", NetText.ProxyTurnedOff, _clock.GetUtcNow())),
            FixKind.ForgetSavedAddresses => (await Task.Run(net.ForgetSavedAddresses, stop).ConfigureAwait(false), (UndoStep?)null),
            _ => (false, null),
        };
        if (!done)
        {
            log.Warning("Windows didn't make the change.");
        }

        return done ? new FixResult(FixOutcome.Done, undo) : FixResult.Failed;
    }

    public async Task<bool> UndoAsync(UndoStep step)
    {
        log.Info($"Undoing: {step.Kind}.");
        if (dryRun)
        {
            log.Info("Test mode, so nothing was changed.");
            return true;
        }

        var done = step.Kind switch
        {
            FixKind.TurnOnWifi => await net.SetWifiAsync(false).ConfigureAwait(false),
            FixKind.TurnOffProxy => await Task.Run(() => net.SetProxy(true)).ConfigureAwait(false),
            _ => false,
        };
        if (!done)
        {
            log.Warning("Windows didn't put it back.");
        }

        return done;
    }
}
