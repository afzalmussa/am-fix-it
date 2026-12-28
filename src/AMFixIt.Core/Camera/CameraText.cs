namespace AMFixIt.Core.Camera;

/// <summary>Everything the camera checks say. Kept together so the wording tests read all of it.</summary>
public static class CameraText
{
    public const string Heading = "Camera not working";

    public const string Checking = "Checking your camera.";

    public const string CouldntRead = "Windows didn't answer when asked about cameras, so nothing could be checked. Click Check again in a moment.";

    public const string TryIt = "Open the Camera app to make sure.";

    // Devices.
    public const string DevicesTitle = "Cameras";

    public const string DevicesUnknown = "Device Manager didn't answer, so cameras couldn't be checked.";

    public const string NoCamera = "Windows can't find a camera.";

    public const string NoCameraHandOff =
        "If it plugs in, unplug it and plug it into another USB socket. On a laptop, look for a sliding cover over the camera, or a key with a camera on it, often F8 or F10. " +
        "If there's still nothing, the camera driver may be missing: AM Update can look for one, or use the support page of the company that made your PC.";

    public static string Found(string name) => $"Windows has found {name}.";

    public static string SwitchedOff(string name) => $"{name} is switched off in Device Manager, so no app can use it.";

    public const string SwitchOnFix = "Switch it on";

    public static string SwitchOnWhatChanges(string name) => $"AM Fix It will switch {name} back on. Windows will ask for permission first.";

    public static string DriverProblem(string name) => $"{name} is there, but Windows says its driver isn't working.";

    public const string DriverHandOff = "Restart the PC first. If that doesn't help, AM Update can look for a newer camera driver, or use the support page of the company that made your PC.";

    // Privacy.
    public const string RuleTitle = "A rule on this PC";

    public const string Rule = "A rule set by an organisation or a program stops every app using the camera. AM Fix It doesn't change rules like this.";

    public const string RuleHandOff = "If this is a work or school PC, ask whoever looks after it. If it's your own PC, a security program may have set it: look in its settings for camera protection.";

    public const string ForPcTitle = "Camera access";

    public const string ForPcOff = "Camera access is switched off for everyone on this PC.";

    public const string ForPcFix = "Switch it on";

    public const string ForPcWhatChanges = "AM Fix It will switch on Camera access in Settings > Privacy & security > Camera, for everyone on this PC. Windows will ask for permission first.";

    public const string ForAppsTitle = "Let apps use your camera";

    public const string ForAppsOff = "Apps aren't allowed to use the camera.";

    public const string ForAppsWhatChanges = "AM Fix It will switch on \"Let apps access your camera\" in Settings > Privacy & security > Camera. You can undo this afterwards.";

    public const string ForDesktopTitle = "Let programs use your camera";

    public const string ForDesktopOff = "Programs such as Zoom, Teams and web browsers aren't allowed to use the camera.";

    public const string ForDesktopWhatChanges = "AM Fix It will switch on \"Let desktop apps access your camera\" in Settings > Privacy & security > Camera. You can undo this afterwards.";

    public const string AllowFix = "Allow it";

    public const string PrivacyFine = "Allowed.";

    public const string PrivacyUnknown = "Allowed, as Windows has never been told otherwise.";

    public static string AppTitle(string name) => $"{name}";

    public static string AppOff(string name) => $"{name} has been stopped from using the camera.";

    public static string AppWhatChanges(string name) => $"AM Fix It will let {name} use the camera again. You can undo this afterwards.";

    // In use.
    public const string InUseTitle = "Programs using the camera";

    public static string InUse(IReadOnlyList<string> names) => names.Count == 1
        ? $"{names[0]} is using the camera now. Some programs won't share it."
        : $"{string.Join(", ", names.SkipLast(1))} and {names[^1]} are using the camera now. Some programs won't share it.";

    public const string InUseHandOff = "If the camera works in one program but not another, close the one that's using it and try again.";

    // Extra buttons.
    public const string OpenCamera = "Open the Camera app";

    public const string CameraAppAddress = "microsoft.windows.camera:";

    public const string PrivacySettings = "Open camera privacy settings";

    public const string PrivacySettingsAddress = "ms-settings:privacy-webcam";

    // What Undo will put back.
    public const string AppsAllowed = "Apps were allowed to use the camera.";

    public const string DesktopAllowed = "Programs were allowed to use the camera.";

    public static string AppAllowed(string name) => $"{name} was allowed to use the camera.";

    // Shown after the hand-off when the camera works but shows nothing.
    public const string BlackPicture =
        "If the camera works but the picture is black, look for a sliding cover over the lens, or a camera key on the keyboard.";
}
