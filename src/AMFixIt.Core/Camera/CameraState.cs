using System.Text.Json.Serialization;

namespace AMFixIt.Core.Camera;

/// <summary>One of Windows' camera privacy switches.</summary>
public enum Access
{
    Allowed,
    Denied,

    /// <summary>Windows didn't say, which on a new PC means allowed.</summary>
    Unknown,
}

/// <summary>A camera as Device Manager lists it.</summary>
/// <param name="ProblemCode">Device Manager's problem code: 0 is working, 22 is switched off.</param>
public sealed record CameraDevice(string InstanceId, string Name, int ProblemCode)
{
    public const int SwitchedOffCode = 22;

    /// <summary>Windows Hello's face camera, which apps can't use for video.</summary>
    [JsonIgnore]
    public bool IsFaceSignIn => Name.Contains("IR Camera", StringComparison.OrdinalIgnoreCase) || Name.Contains(" IR ", StringComparison.OrdinalIgnoreCase);

    [JsonIgnore]
    public bool IsSwitchedOff => ProblemCode == SwitchedOffCode;

    [JsonIgnore]
    public bool Works => ProblemCode == 0;
}

/// <summary>An app from the Microsoft Store, by its Windows id and a name to show.</summary>
public sealed record CameraApp(string Id, string Name);

/// <summary>Everything the camera checks look at, and what goes into a support file.</summary>
public sealed record CameraState(IReadOnlyList<CameraDevice> Devices)
{
    public bool DevicesUnknown { get; init; }

    /// <summary>A rule set by an organisation or a program stops every app using the camera.</summary>
    public bool BlockedByRule { get; init; }

    /// <summary>"Camera access", for everyone on the PC.</summary>
    public Access ForPc { get; init; } = Access.Unknown;

    /// <summary>"Let apps access your camera", for the signed-in person.</summary>
    public Access ForApps { get; init; } = Access.Unknown;

    /// <summary>"Let desktop apps access your camera".</summary>
    public Access ForDesktopApps { get; init; } = Access.Unknown;

    /// <summary>Store apps the person has switched off one by one.</summary>
    public IReadOnlyList<CameraApp> DeniedApps { get; init; } = [];

    /// <summary>Programs using the camera right now, by name.</summary>
    public IReadOnlyList<string> InUseBy { get; init; } = [];

    [JsonIgnore]
    public IEnumerable<CameraDevice> ForVideo => Devices.Where(d => !d.IsFaceSignIn);
}

/// <summary>Reads and changes the camera settings. Behind an interface so the checks can be tested without a camera.</summary>
public interface ICameraSystem
{
    Task<CameraState> ReadAsync(CancellationToken stop = default);

    bool SetForApps(bool allowed);

    bool SetForDesktopApps(bool allowed);

    bool SetForApp(string id, bool allowed);
}

public static class CameraApps
{
    private static readonly Dictionary<string, string> Known = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Microsoft.WindowsCamera"] = "Camera",
        ["MSTeams"] = "Microsoft Teams",
        ["MicrosoftTeams"] = "Microsoft Teams",
        ["Microsoft.SkypeApp"] = "Skype",
        ["5319275A.WhatsAppDesktop"] = "WhatsApp",
        ["Microsoft.WindowsStore"] = "Microsoft Store",
        ["Microsoft.People"] = "People",
        ["Microsoft.MicrosoftEdge"] = "Microsoft Edge",
        ["Microsoft.WindowsFeedbackHub"] = "Feedback Hub",
    };

    /// <summary>Device Manager's Image class also holds scanners. Webcams in it have camera or video in their name.</summary>
    public static bool IsCameraName(string name) =>
        (name.Contains("cam", StringComparison.OrdinalIgnoreCase) || name.Contains("video", StringComparison.OrdinalIgnoreCase)) &&
        !name.Contains("scan", StringComparison.OrdinalIgnoreCase);

    /// <summary>A name to show for a Store app's id, such as "Camera" for Microsoft.WindowsCamera_8wekyb3d8bbwe.</summary>
    public static string NameOf(string id)
    {
        var name = id.Split('_')[0];
        if (Known.TryGetValue(name, out var known))
        {
            return known;
        }

        var last = name[(name.LastIndexOf('.') + 1)..];
        return last.Length > 0 ? last : name;
    }

    /// <summary>A program's name from its saved path, which Windows writes with # in place of \, such as C:#Program Files#Zoom#bin#Zoom.exe.</summary>
    public static string ProgramName(string path)
    {
        var file = path.Replace('#', '\\').Split('\\')[^1];
        return file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? file[..^4] : file;
    }
}
