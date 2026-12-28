using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Support;

namespace AMFixIt.Core.Sound;

/// <summary>"No sound": reads Windows' sound settings, checks them, and makes and undoes the sound fixes.</summary>
public sealed class SoundProblem(ISoundSystem sound, SoundFixes fixes, IAppLog log) : IProblem
{
    private SoundState? _state;

    public string Name => SupportFile.SoundProblem;

    public string Heading => SoundText.Heading;

    public string CheckingText => SoundText.Checking;

    public string CouldntReadText => SoundText.CouldntRead;

    public async Task<IReadOnlyList<Finding>> CheckAsync(CancellationToken stop = default)
    {
        _state = null;
        var state = await sound.ReadAsync(stop).ConfigureAwait(false);
        _state = state;
        var found = SoundChecker.Check(state);
        log.Info($"Sound checked: {string.Join(", ", found.Select(f => $"{f.Id} {f.State}"))}.");
        return found;
    }

    public string Summary(IReadOnlyList<Finding> found) => FixText.Summary(found, SoundText.TryIt);

    public Task<FixResult> ApplyAsync(FixOffer fix, CancellationToken stop = default) =>
        _state is { } state ? fixes.ApplyAsync(fix, state, stop) : Task.FromResult(FixResult.Failed);

    public bool Owns(UndoStep step) => step.Kind is FixKind.ChooseOutput or FixKind.TurnUpOutput or FixKind.TurnUpApp or FixKind.SwitchOnOutput;

    public Task<bool> UndoAsync(UndoStep step) => fixes.UndoAsync(step);

    public string? SupportDetails(string version, string windows, DateTimeOffset saved) =>
        _state is { } state ? SupportFile.ForSound(state, version, windows, saved).Write() : null;
}
