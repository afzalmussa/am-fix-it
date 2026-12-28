using AMFixIt.Core.Camera;
using AMFixIt.Core.Fixing;
using AMFixIt.Tests.Sound;
using AMFixIt.Tests.Support;

namespace AMFixIt.Tests.Camera;

internal sealed class FakeCamera(CameraState state) : ICameraSystem
{
    public CameraState State { get; set; } = state;

    public List<string> Calls { get; } = [];

    public Task<CameraState> ReadAsync(CancellationToken stop = default) => Task.FromResult(State);

    public bool SetForApps(bool allowed) => Did($"apps {allowed}");

    public bool SetForDesktopApps(bool allowed) => Did($"desktop {allowed}");

    public bool SetForApp(string id, bool allowed) => Did($"app {id} {allowed}");

    private bool Did(string call)
    {
        Calls.Add(call);
        return true;
    }
}

public class CameraTests
{
    private static readonly CameraDevice Webcam = new(@"USB\CAM", "Integrated Webcam", 0);

    [Fact]
    public void The_pc_switch_needs_permission_and_hides_the_switches_under_it()
    {
        var found = CameraChecker.Check(new CameraState([Webcam]) { ForPc = Access.Denied, ForApps = Access.Denied });

        Assert.Equal(CameraChecker.ForPcId, found[^1].Id);
        Assert.True(found[^1].Fix?.NeedsPermission);
        Assert.DoesNotContain(found, f => f.Id == CameraChecker.ForAppsId);
    }

    [Fact]
    public void The_person_s_own_switches_need_no_permission()
    {
        var found = CameraChecker.Check(new CameraState([Webcam]) { ForDesktopApps = Access.Denied, DeniedApps = [new CameraApp("Microsoft.WindowsCamera_8wekyb3d8bbwe", "Camera")] });

        Assert.All(found.Where(f => f.Fix is not null), f => Assert.False(f.Fix!.NeedsPermission));
        Assert.Equal("Microsoft.WindowsCamera_8wekyb3d8bbwe", found.Single(f => f.Fix?.Kind == FixKind.AllowCameraForApp).Fix?.Target);
    }

    [Fact]
    public void A_working_camera_still_mentions_a_cover_over_the_lens()
    {
        var found = CameraChecker.Check(new CameraState([Webcam]));

        Assert.Contains("cover", found[0].HandOff, StringComparison.Ordinal);
    }

    [Fact]
    public void Two_programs_using_the_camera_are_named_together()
    {
        Assert.Equal("Zoom and Teams are using the camera now. Some programs won't share it.", CameraText.InUse(["Zoom", "Teams"]));
    }

    [Theory]
    [InlineData("Microsoft.WindowsCamera_8wekyb3d8bbwe", "Camera")]
    [InlineData("MSTeams_8wekyb3d8bbwe", "Microsoft Teams")]
    [InlineData("SomeMaker.PhotoBooth_abc123", "PhotoBooth")]
    public void Store_apps_get_a_name_people_know(string id, string expected)
    {
        Assert.Equal(expected, CameraApps.NameOf(id));
    }

    [Fact]
    public void A_program_is_named_without_its_path()
    {
        Assert.Equal("Zoom", CameraApps.ProgramName(@"C:#Users#Sam#AppData#Roaming#Zoom#bin#Zoom.exe"));
    }

    [Theory]
    [InlineData("USB Video Device", true)]
    [InlineData("HD Pro Webcam C920", true)]
    [InlineData("Canon LiDE 300 Scanner", false)]
    [InlineData("EPSON ET-2810 Series", false)]
    public void Scanners_are_not_taken_for_cameras(string name, bool expected)
    {
        Assert.Equal(expected, CameraApps.IsCameraName(name));
    }

    [Theory]
    [InlineData(FixKind.AllowCameraForApps, null, "apps True", "apps False")]
    [InlineData(FixKind.AllowCameraForDesktopApps, null, "desktop True", "desktop False")]
    [InlineData(FixKind.AllowCameraForApp, "Cam_1", "app Cam_1 True", "app Cam_1 False")]
    public async Task Switches_are_turned_on_and_undone(FixKind kind, string? target, string change, string undo)
    {
        var state = new CameraState([Webcam]) { DeniedApps = [new CameraApp("Cam_1", "Camera")] };
        var camera = new FakeCamera(state);
        var fixes = new CameraFixes(camera, new FakePermission(), new MemoryLog());

        var result = await fixes.ApplyAsync(new FixOffer(kind, target, "", ""), state);

        Assert.Equal([change], camera.Calls);
        Assert.True(await fixes.UndoAsync(result.Undo!));
        Assert.Equal(undo, camera.Calls[^1]);
    }

    [Fact]
    public async Task An_app_that_was_not_switched_off_is_refused()
    {
        var state = new CameraState([Webcam]);
        var camera = new FakeCamera(state);

        var result = await new CameraFixes(camera, new FakePermission(), new MemoryLog()).ApplyAsync(new FixOffer(FixKind.AllowCameraForApp, "Other_1", "", ""), state);

        Assert.Equal(FixOutcome.Failed, result.Outcome);
        Assert.Empty(camera.Calls);
    }

    [Fact]
    public async Task The_pc_switch_goes_to_the_helper()
    {
        var helper = new FakePermission();
        var camera = new FakeCamera(new CameraState([Webcam]));

        await new CameraFixes(camera, helper, new MemoryLog()).ApplyAsync(new FixOffer(FixKind.AllowCameraForPc, null, "", "", NeedsPermission: true), camera.State);

        Assert.Equal(new PermissionRequest(FixKind.AllowCameraForPc, null), helper.Asked.Single());
        Assert.Empty(camera.Calls);
    }

    [Fact]
    public async Task The_problem_owns_its_undo_and_saves_a_support_file()
    {
        var camera = new FakeCamera(new CameraState([Webcam]) { InUseBy = ["Zoom"] });
        var problem = new CameraProblem(camera, new CameraFixes(camera, new FakePermission(), new MemoryLog()), new MemoryLog());

        await problem.CheckAsync();

        Assert.True(problem.Owns(new UndoStep(FixKind.AllowCameraForApps, "apps", "", DateTimeOffset.UnixEpoch)));
        Assert.False(problem.Owns(new UndoStep(FixKind.TurnOnWifi, "wifi", "", DateTimeOffset.UnixEpoch)));
        Assert.Contains("\"problem\": \"camera\"", problem.SupportDetails("0.4.0", "Windows 11", DateTimeOffset.UnixEpoch), StringComparison.Ordinal);
    }
}
