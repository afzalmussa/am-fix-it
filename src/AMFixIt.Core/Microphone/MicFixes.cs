using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Privacy;
using AMFixIt.Core.Sound;

namespace AMFixIt.Core.Microphone;

/// <summary>
/// Makes one microphone fix. Microphones are changed through the same Windows functions as speakers, and the privacy
/// switches through the microphone's own privacy page.
/// </summary>
public sealed class MicFixes(ISoundSystem sound, IPrivacySwitches privacy, IPermissionHelper permission, IAppLog log, TimeProvider? clock = null, bool dryRun = false)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public async Task<FixResult> ApplyAsync(FixOffer fix, MicState before, CancellationToken stop = default)
    {
        log.Info($"Fixing: {fix.Kind}.");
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
        var input = before.Inputs.FirstOrDefault(i => i.Id == fix.Target);
        (Func<bool>? Change, UndoStep? Undo) picked = fix.Kind switch
        {
            FixKind.ChooseInput when input is not null => (() => sound.ChooseOutput(input.Id),
                before.Default is { } previous ? new UndoStep(FixKind.ChooseInput, input.Id, MicText.Moved(input.Name, previous.Name), now) { PreviousOutput = previous.Id } : null),
            FixKind.TurnUpInput when input is not null => (() => sound.SetOutputVolume(input.Id, input.Volume is null or < SoundChecker.TooQuiet ? SoundChecker.HalfWay : null, false),
                new UndoStep(FixKind.TurnUpInput, input.Id, MicText.TurnedUp(input.Name), now) { Volume = input.Volume, Muted = input.Muted }),
            FixKind.SwitchOnInput when input is not null => (() => sound.SwitchOutput(input.Id, true), new UndoStep(FixKind.SwitchOnInput, input.Id, MicText.SwitchedOn(input.Name), now)),
            FixKind.AllowMicrophoneForApps => (() => privacy.SetForApps(true), new UndoStep(FixKind.AllowMicrophoneForApps, "apps", MicText.AppsAllowed, now)),
            FixKind.AllowMicrophoneForDesktopApps => (() => privacy.SetForDesktopApps(true), new UndoStep(FixKind.AllowMicrophoneForDesktopApps, "desktop", MicText.DesktopAllowed, now)),
            FixKind.AllowMicrophoneForApp when before.Privacy.DeniedApps.FirstOrDefault(a => a.Id == fix.Target) is { } app =>
                (() => privacy.SetForApp(app.Id, true), new UndoStep(FixKind.AllowMicrophoneForApp, app.Id, MicText.AppAllowed(app.Name), now)),
            _ => (null, null),
        };
        var (change, undo) = picked;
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
        log.Info($"Undoing: {step.Kind}.");
        if (dryRun)
        {
            return true;
        }

        var done = await Task.Run(() => step.Kind switch
        {
            FixKind.ChooseInput => step.PreviousOutput is { } previous && sound.ChooseOutput(previous),
            FixKind.TurnUpInput => sound.SetOutputVolume(step.Target, step.Volume, step.Muted),
            FixKind.SwitchOnInput => sound.SwitchOutput(step.Target, false),
            FixKind.AllowMicrophoneForApps => privacy.SetForApps(false),
            FixKind.AllowMicrophoneForDesktopApps => privacy.SetForDesktopApps(false),
            FixKind.AllowMicrophoneForApp => privacy.SetForApp(step.Target, false),
            _ => false,
        }).ConfigureAwait(false);
        if (!done)
        {
            log.Warning("Windows didn't put it back.");
        }

        return done;
    }
}
