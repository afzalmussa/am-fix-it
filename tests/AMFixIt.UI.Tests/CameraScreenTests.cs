using AMFixIt.Core.Camera;
using AMFixIt.Core.Fixing;
using AMFixIt.ViewModels;

namespace AMFixIt.UI.Tests;

internal sealed class FakeCameraSystem(CameraState state) : ICameraSystem
{
    public CameraState State { get; set; } = state;

    public Task<CameraState> ReadAsync(CancellationToken stop = default) => Task.FromResult(State);

    public bool SetForApps(bool allowed)
    {
        State = State with { ForApps = allowed ? Access.Allowed : Access.Denied };
        return true;
    }

    public bool SetForDesktopApps(bool allowed)
    {
        State = State with { ForDesktopApps = allowed ? Access.Allowed : Access.Denied };
        return true;
    }

    public bool SetForApp(string id, bool allowed) => true;
}

public class CameraScreenTests
{
    [Fact]
    public async Task Programs_blocked_from_the_camera_are_allowed_and_can_be_undone()
    {
        var camera = new FakeCameraSystem(new CameraState([new CameraDevice(@"USB\CAM", "Integrated Webcam", 0)]) { ForDesktopApps = Access.Denied });
        var log = new MemoryLog();
        var last = new LastFix(Path.Combine(Path.GetTempPath(), "amfixit-ui-tests", Guid.NewGuid().ToString("N"), "last-fix.json"), log);
        var shell = new FakeShell();
        var screen = new ProblemViewModel(new CameraProblem(camera, new CameraFixes(camera, new FakePermission(), log), log), CameraActions.Make(shell), last, new FakeDialogs(), log);
        await screen.LoadAsync();

        await screen.Findings.Single(f => f.HasFix).FixCommand.ExecuteAsync(null);

        Assert.StartsWith(FixText.Fixed(CameraText.ForDesktopTitle), screen.NewsText);
        Assert.Equal(CameraText.DesktopAllowed, last.Read()?.Description);

        await screen.UndoCommand.ExecuteAsync(null);
        Assert.Equal(Access.Denied, camera.State.ForDesktopApps);

        await screen.Actions[0].Run.ExecuteAsync(null);
        Assert.Equal([CameraText.CameraAppAddress], shell.Opened);
    }
}
