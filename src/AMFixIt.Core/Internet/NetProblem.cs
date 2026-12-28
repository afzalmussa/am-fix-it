using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Support;

namespace AMFixIt.Core.Internet;

/// <summary>"No Wi-Fi or internet": reads the connection, checks it link by link, and makes and undoes the fixes.</summary>
public sealed class NetProblem(INetSystem net, NetFixes fixes, IAppLog log) : IProblem
{
    private NetState? _state;

    public string Name => SupportFile.InternetProblem;

    public string Heading => NetText.Heading;

    public string CheckingText => NetText.Checking;

    public string CouldntReadText => NetText.CouldntRead;

    public async Task<IReadOnlyList<Finding>> CheckAsync(CancellationToken stop = default)
    {
        _state = null;
        var state = await net.ReadAsync(stop).ConfigureAwait(false);
        _state = state;
        var found = NetChecker.Check(state);
        log.Info($"Connection checked: {string.Join(", ", found.Select(f => $"{f.Id} {f.State}"))}.");
        return found;
    }

    public string Summary(IReadOnlyList<Finding> found) => FixText.Summary(found, NetText.TryIt);

    public Task<FixResult> ApplyAsync(FixOffer fix, CancellationToken stop = default) =>
        _state is null ? Task.FromResult(FixResult.Failed) : fixes.ApplyAsync(fix, stop);

    public bool Owns(UndoStep step) => step.Kind is FixKind.TurnOnWifi or FixKind.TurnOffProxy;

    public Task<bool> UndoAsync(UndoStep step) => fixes.UndoAsync(step);

    public string? SupportDetails(string version, string windows, DateTimeOffset saved) =>
        _state is { } state ? SupportFile.ForInternet(state, version, windows, saved).Write() : null;
}
