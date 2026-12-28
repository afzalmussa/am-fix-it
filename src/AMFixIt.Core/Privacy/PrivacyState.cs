using AMFixIt.Core.Camera;

namespace AMFixIt.Core.Privacy;

/// <summary>
/// One of Windows' privacy pages, such as Settings > Privacy &amp; security > Microphone: the switches for the PC, for
/// apps and for desktop programs, apps switched off one by one, and what's using it now.
/// </summary>
public sealed record PrivacyState
{
    public bool BlockedByRule { get; init; }

    public Access ForPc { get; init; } = Access.Unknown;

    public Access ForApps { get; init; } = Access.Unknown;

    public Access ForDesktopApps { get; init; } = Access.Unknown;

    public IReadOnlyList<CameraApp> DeniedApps { get; init; } = [];

    public IReadOnlyList<string> InUseBy { get; init; } = [];
}

/// <summary>Reads and changes one privacy page's switches for the signed-in person.</summary>
public interface IPrivacySwitches
{
    PrivacyState Read();

    bool SetForApps(bool allowed);

    bool SetForDesktopApps(bool allowed);

    bool SetForApp(string id, bool allowed);
}
