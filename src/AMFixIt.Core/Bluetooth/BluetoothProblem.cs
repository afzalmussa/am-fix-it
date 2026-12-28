using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Support;

namespace AMFixIt.Core.Bluetooth;

/// <summary>"Bluetooth won't connect", a Pro screen.</summary>
public sealed class BluetoothProblem(IBluetoothSystem bluetooth, IPermissionHelper permission, IAppLog log, TimeProvider? clock = null, bool dryRun = false) : IProblem
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private BluetoothState? _state;

    public string Name => SupportFile.BluetoothProblem;

    public string Heading => BluetoothText.Heading;

    public string CheckingText => BluetoothText.Checking;

    public string CouldntReadText => BluetoothText.CouldntRead;

    public async Task<IReadOnlyList<Finding>> CheckAsync(CancellationToken stop = default)
    {
        _state = null;
        var state = await bluetooth.ReadAsync(stop).ConfigureAwait(false);
        _state = state;
        var found = BluetoothChecker.Check(state);
        log.Info($"Bluetooth checked: {string.Join(", ", found.Select(f => $"{f.Id} {f.State}"))}.");
        return found;
    }

    public string Summary(IReadOnlyList<Finding> found) => FixText.Summary(found, BluetoothText.TryIt);

    public async Task<FixResult> ApplyAsync(FixOffer fix, CancellationToken stop = default)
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

        if (fix.Kind != FixKind.TurnOnBluetooth || !await bluetooth.SetRadioAsync(true).ConfigureAwait(false))
        {
            return FixResult.Failed;
        }

        return new FixResult(FixOutcome.Done, new UndoStep(FixKind.TurnOnBluetooth, "bluetooth", BluetoothText.TurnedOn, _clock.GetUtcNow()));
    }

    public bool Owns(UndoStep step) => step.Kind == FixKind.TurnOnBluetooth;

    public Task<bool> UndoAsync(UndoStep step) => dryRun ? Task.FromResult(true) : bluetooth.SetRadioAsync(false);

    public string? SupportDetails(string version, string windows, DateTimeOffset saved) =>
        _state is { } state ? SupportFile.ForBluetooth(state, version, windows, saved).Write() : null;
}
