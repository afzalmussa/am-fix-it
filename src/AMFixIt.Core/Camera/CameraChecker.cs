using AMFixIt.Core.Fixing;

namespace AMFixIt.Core.Camera;

/// <summary>Decides why the camera won't work: the device first, then each of Windows' privacy switches, outermost first.</summary>
public static class CameraChecker
{
    public const string DevicesId = "camera.devices";
    public const string RuleId = "camera.rule";
    public const string ForPcId = "camera.pc";
    public const string ForAppsId = "camera.apps";
    public const string ForDesktopId = "camera.desktop";
    public const string AppIdPrefix = "camera.app.";
    public const string InUseId = "camera.inuse";

    public static IReadOnlyList<Finding> Check(CameraState state)
    {
        var found = new List<Finding> { Devices(state, out var any) };
        if (!any)
        {
            return found;
        }

        // A rule overrides every switch below it, so those would only mislead.
        if (state.BlockedByRule)
        {
            found.Add(new Finding(RuleId, CheckState.Problem, CameraText.RuleTitle, CameraText.Rule, HandOff: CameraText.RuleHandOff));
            return found;
        }

        if (state.ForPc == Access.Denied)
        {
            found.Add(new Finding(ForPcId, CheckState.Problem, CameraText.ForPcTitle, CameraText.ForPcOff,
                new FixOffer(FixKind.AllowCameraForPc, null, CameraText.ForPcFix, CameraText.ForPcWhatChanges, NeedsPermission: true)));
            return found;
        }

        // With "Let apps access your camera" off, Settings greys out every switch under it, programs included.
        found.Add(Switch(ForAppsId, CameraText.ForAppsTitle, state.ForApps, CameraText.ForAppsOff, FixKind.AllowCameraForApps, CameraText.ForAppsWhatChanges));
        if (state.ForApps == Access.Denied)
        {
            return found;
        }

        found.Add(Switch(ForDesktopId, CameraText.ForDesktopTitle, state.ForDesktopApps, CameraText.ForDesktopOff, FixKind.AllowCameraForDesktopApps, CameraText.ForDesktopWhatChanges));

        // Turned off one by one, perhaps on purpose, so only worth a look.
        found.AddRange(state.DeniedApps.Select(app => new Finding(AppIdPrefix + app.Id, CheckState.WorthALook, CameraText.AppTitle(app.Name), CameraText.AppOff(app.Name),
            new FixOffer(FixKind.AllowCameraForApp, app.Id, CameraText.AllowFix, CameraText.AppWhatChanges(app.Name)))));

        if (state.InUseBy.Count > 0)
        {
            found.Add(new Finding(InUseId, CheckState.WorthALook, CameraText.InUseTitle, CameraText.InUse(state.InUseBy), HandOff: CameraText.InUseHandOff));
        }

        return found;
    }

    private static Finding Devices(CameraState state, out bool any)
    {
        any = false;
        if (state.DevicesUnknown)
        {
            return new Finding(DevicesId, CheckState.CantTell, CameraText.DevicesTitle, CameraText.DevicesUnknown);
        }

        var cameras = state.ForVideo.ToList();
        if (cameras.FirstOrDefault(c => c.Works) is { } working)
        {
            any = true;
            return new Finding(DevicesId, CheckState.Fine, CameraText.DevicesTitle, CameraText.Found(working.Name), HandOff: CameraText.BlackPicture);
        }

        if (cameras.FirstOrDefault(c => c.IsSwitchedOff) is { } off)
        {
            return new Finding(DevicesId, CheckState.Problem, CameraText.DevicesTitle, CameraText.SwitchedOff(off.Name),
                new FixOffer(FixKind.SwitchOnDevice, off.InstanceId, CameraText.SwitchOnFix, CameraText.SwitchOnWhatChanges(off.Name), NeedsPermission: true));
        }

        return cameras.FirstOrDefault() is { } broken
            ? new Finding(DevicesId, CheckState.Problem, CameraText.DevicesTitle, CameraText.DriverProblem(broken.Name), HandOff: CameraText.DriverHandOff)
            : new Finding(DevicesId, CheckState.Problem, CameraText.DevicesTitle, CameraText.NoCamera, HandOff: CameraText.NoCameraHandOff);
    }

    private static Finding Switch(string id, string title, Access access, string off, FixKind kind, string whatChanges) => access switch
    {
        Access.Denied => new Finding(id, CheckState.Problem, title, off, new FixOffer(kind, null, CameraText.AllowFix, whatChanges)),
        Access.Allowed => new Finding(id, CheckState.Fine, title, CameraText.PrivacyFine),
        _ => new Finding(id, CheckState.Fine, title, CameraText.PrivacyUnknown),
    };
}
