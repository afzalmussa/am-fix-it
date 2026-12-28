using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;

namespace AMFixIt.Core.Camera;

/// <summary>Makes one camera fix. Whether it worked is decided by checking again.</summary>
public sealed class CameraFixes(ICameraSystem camera, IPermissionHelper permission, IAppLog log, TimeProvider? clock = null, bool dryRun = false)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public async Task<FixResult> ApplyAsync(FixOffer fix, CameraState before, CancellationToken stop = default)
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

        var now = _clock.GetUtcNow();
        var (change, undo) = fix switch
        {
            { Kind: FixKind.AllowCameraForApps } => ((Func<bool>)(() => camera.SetForApps(true)), new UndoStep(FixKind.AllowCameraForApps, "apps", CameraText.AppsAllowed, now)),
            { Kind: FixKind.AllowCameraForDesktopApps } => (() => camera.SetForDesktopApps(true), new UndoStep(FixKind.AllowCameraForDesktopApps, "desktop", CameraText.DesktopAllowed, now)),
            { Kind: FixKind.AllowCameraForApp, Target: { } id } when before.DeniedApps.FirstOrDefault(a => a.Id == id) is { } app =>
                (() => camera.SetForApp(id, true), new UndoStep(FixKind.AllowCameraForApp, id, CameraText.AppAllowed(app.Name), now)),
            _ => ((Func<bool>?)null, (UndoStep?)null),
        };
        if (change is null)
        {
            return FixResult.Failed;
        }

        var done = await Task.Run(change, stop).ConfigureAwait(false);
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

        var done = await Task.Run(() => step.Kind switch
        {
            FixKind.AllowCameraForApps => camera.SetForApps(false),
            FixKind.AllowCameraForDesktopApps => camera.SetForDesktopApps(false),
            FixKind.AllowCameraForApp => camera.SetForApp(step.Target, false),
            _ => false,
        }).ConfigureAwait(false);
        if (!done)
        {
            log.Warning("Windows didn't put it back.");
        }

        return done;
    }
}
