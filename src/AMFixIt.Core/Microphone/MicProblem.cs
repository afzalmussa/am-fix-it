using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Support;

namespace AMFixIt.Core.Microphone;

/// <summary>"Microphone not working", a Pro screen.</summary>
public sealed class MicProblem(IMicSystem mic, MicFixes fixes, IAppLog log) : IProblem
{
    private MicState? _state;

    public string Name => SupportFile.MicrophoneProblem;

    public string Heading => MicText.Heading;

    public string CheckingText => MicText.Checking;

    public string CouldntReadText => MicText.CouldntRead;

    public async Task<IReadOnlyList<Finding>> CheckAsync(CancellationToken stop = default)
    {
        _state = null;
        var state = await mic.ReadAsync(stop).ConfigureAwait(false);
        _state = state;
        var found = MicChecker.Check(state);
        log.Info($"Microphone checked: {string.Join(", ", found.Select(f => $"{f.Id} {f.State}"))}.");
        return found;
    }

    public string Summary(IReadOnlyList<Finding> found) => FixText.Summary(found, MicText.TryIt);

    public Task<FixResult> ApplyAsync(FixOffer fix, CancellationToken stop = default) =>
        _state is { } state ? fixes.ApplyAsync(fix, state, stop) : Task.FromResult(FixResult.Failed);

    public bool Owns(UndoStep step) => step.Kind is FixKind.ChooseInput or FixKind.TurnUpInput or FixKind.SwitchOnInput
        or FixKind.AllowMicrophoneForApps or FixKind.AllowMicrophoneForDesktopApps or FixKind.AllowMicrophoneForApp;

    public Task<bool> UndoAsync(UndoStep step) => fixes.UndoAsync(step);

    public string? SupportDetails(string version, string windows, DateTimeOffset saved) =>
        _state is { } state ? SupportFile.ForMicrophone(state, version, windows, saved).Write() : null;
}
