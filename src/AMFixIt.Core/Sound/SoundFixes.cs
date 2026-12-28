using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;

namespace AMFixIt.Core.Sound;

/// <summary>
/// Makes one sound fix and remembers what was there before, so it can be put back. Whether it worked is decided by
/// checking again, never by the fix itself.
/// </summary>
public sealed class SoundFixes(ISoundSystem sound, IPermissionHelper permission, IAppLog log, TimeProvider? clock = null, bool dryRun = false)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    /// <param name="before">What the check saw, so the undo puts back what was really there.</param>
    public async Task<FixResult> ApplyAsync(FixOffer fix, SoundState before, CancellationToken stop = default)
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

        if (fix.Target is not { } target)
        {
            return FixResult.Failed;
        }

        return fix.Kind switch
        {
            FixKind.ChooseOutput => await Run(() => sound.ChooseOutput(target), () => ChooseUndo(target, before)).ConfigureAwait(false),
            FixKind.TurnUpOutput when Find(before, target) is { } output => await Run(
                () => sound.SetOutputVolume(target, TurnUpTo(output.Volume), false),
                () => new UndoStep(FixKind.TurnUpOutput, target, SoundText.TurnedUp(output.Name), _clock.GetUtcNow()) { Volume = output.Volume, Muted = output.Muted }).ConfigureAwait(false),
            FixKind.TurnUpApp when fix.Output is { } on && before.Apps.FirstOrDefault(a => a.Session == target) is { } app => await Run(
                () => sound.SetAppVolume(on, target, TurnUpTo(app.Volume), false),
                () => new UndoStep(FixKind.TurnUpApp, target, SoundText.TurnedUp(app.Name), _clock.GetUtcNow()) { Volume = app.Volume, Muted = app.Muted, Output = on }).ConfigureAwait(false),
            FixKind.SwitchOnOutput when Find(before, target) is { } output => await Run(
                () => sound.SwitchOutput(target, true),
                () => new UndoStep(FixKind.SwitchOnOutput, target, SoundText.SwitchedOn(output.Name), _clock.GetUtcNow())).ConfigureAwait(false),
            _ => FixResult.Failed,
        };
    }

    /// <returns>False if Windows wouldn't put it back, such as when the program has since closed.</returns>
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
            FixKind.ChooseOutput => step.PreviousOutput is { } previous && sound.ChooseOutput(previous),
            FixKind.TurnUpOutput => sound.SetOutputVolume(step.Target, step.Volume, step.Muted),
            FixKind.TurnUpApp => step.Output is { } on && sound.SetAppVolume(on, step.Target, step.Volume, step.Muted),
            FixKind.SwitchOnOutput => sound.SwitchOutput(step.Target, false),
            _ => false,
        }).ConfigureAwait(false);
        if (!done)
        {
            log.Warning("Windows didn't put it back.");
        }

        return done;
    }

    private async Task<FixResult> Run(Func<bool> change, Func<UndoStep?> undo)
    {
        // Worked out before the change, from what the check saw.
        var step = undo();
        var done = await Task.Run(change).ConfigureAwait(false);
        if (!done)
        {
            log.Warning("Windows didn't make the change.");
        }

        return done ? new FixResult(FixOutcome.Done, step) : FixResult.Failed;
    }

    private UndoStep? ChooseUndo(string target, SoundState before) =>
        before.Default is { } previous && previous.Id != target
            ? new UndoStep(FixKind.ChooseOutput, target, SoundText.Moved(Find(before, target)?.Name ?? previous.Name, previous.Name), _clock.GetUtcNow()) { PreviousOutput = previous.Id }
            : null;

    private static SoundOutput? Find(SoundState state, string id) => state.Outputs.FirstOrDefault(o => o.Id == id);

    /// <summary>A very quiet volume goes up to half way. Anything louder is left alone, and only unmuted.</summary>
    private static double? TurnUpTo(double? volume) => volume is null or < SoundChecker.TooQuiet ? SoundChecker.HalfWay : null;
}
