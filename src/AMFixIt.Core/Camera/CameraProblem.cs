using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Support;

namespace AMFixIt.Core.Camera;

/// <summary>"Camera not working": reads the cameras and privacy settings, checks them, and makes and undoes the fixes.</summary>
public sealed class CameraProblem(ICameraSystem camera, CameraFixes fixes, IAppLog log) : IProblem
{
    private CameraState? _state;

    public string Name => SupportFile.CameraProblem;

    public string Heading => CameraText.Heading;

    public string CheckingText => CameraText.Checking;

    public string CouldntReadText => CameraText.CouldntRead;

    public async Task<IReadOnlyList<Finding>> CheckAsync(CancellationToken stop = default)
    {
        _state = null;
        var state = await camera.ReadAsync(stop).ConfigureAwait(false);
        _state = state;
        var found = CameraChecker.Check(state);
        log.Info($"Camera checked: {string.Join(", ", found.Select(f => $"{f.Id} {f.State}"))}.");
        return found;
    }

    public string Summary(IReadOnlyList<Finding> found) => FixText.Summary(found, CameraText.TryIt);

    public Task<FixResult> ApplyAsync(FixOffer fix, CancellationToken stop = default) =>
        _state is { } state ? fixes.ApplyAsync(fix, state, stop) : Task.FromResult(FixResult.Failed);

    public bool Owns(UndoStep step) => step.Kind is FixKind.AllowCameraForApps or FixKind.AllowCameraForDesktopApps or FixKind.AllowCameraForApp;

    public Task<bool> UndoAsync(UndoStep step) => fixes.UndoAsync(step);

    public string? SupportDetails(string version, string windows, DateTimeOffset saved) =>
        _state is { } state ? SupportFile.ForCamera(state, version, windows, saved).Write() : null;
}
