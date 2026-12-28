using System.Management;
using System.Runtime.InteropServices;
using AMFixIt.Core.Camera;
using AMFixIt.Core.Logging;
using Microsoft.Win32;

namespace AMFixIt.Windows.Camera;

/// <summary>
/// Reads the cameras from Device Manager and Windows' camera privacy switches from the same registry values Settings
/// uses. Programs that used the camera are kept by name only, never by their full path.
/// </summary>
public sealed class WindowsCameraSystem(IAppLog log) : ICameraSystem
{
    /// <summary>Where Settings > Privacy & security > Camera keeps its switches, both for the PC and for each person.</summary>
    public const string ConsentKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\webcam";

    private const string DesktopApps = "NonPackaged";

    public Task<CameraState> ReadAsync(CancellationToken stop = default) => Task.Run(() =>
    {
        var devices = ReadDevices();
        var state = new CameraState(devices ?? [])
        {
            DevicesUnknown = devices is null,
            BlockedByRule = ReadRule(),
            ForPc = ReadAccess(Registry.LocalMachine, ConsentKey),
            ForApps = ReadAccess(Registry.CurrentUser, ConsentKey),
            ForDesktopApps = ReadAccess(Registry.CurrentUser, $@"{ConsentKey}\{DesktopApps}"),
            DeniedApps = ReadDeniedApps(),
            InUseBy = ReadInUse(),
        };
        log.Info($"Camera: {string.Join(", ", state.Devices.Select(d => $"{(d.IsFaceSignIn ? "face sign-in" : "camera")} code {d.ProblemCode}"))}; rule {state.BlockedByRule}, " +
                 $"PC {state.ForPc}, apps {state.ForApps}, programs {state.ForDesktopApps}, {state.DeniedApps.Count} apps switched off, {state.InUseBy.Count} using it.");
        return state;
    }, stop);

    private List<CameraDevice>? ReadDevices()
    {
        try
        {
            using var search = new ManagementObjectSearcher("SELECT PNPDeviceID, Name, PNPClass, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE PNPClass = 'Camera' OR PNPClass = 'Image'");
            var cameras = new List<CameraDevice>();
            foreach (var found in search.Get().Cast<ManagementObject>())
            {
                using (found)
                {
                    var name = found["Name"] as string ?? "";

                    // The Image class also holds scanners. Webcams in it have camera or video in their name.
                    if (found["PNPClass"] as string == "Image" && !CameraApps.IsCameraName(name))
                    {
                        continue;
                    }

                    cameras.Add(new CameraDevice(found["PNPDeviceID"] as string ?? "", name, found["ConfigManagerErrorCode"] is uint code ? (int)code : 0));
                }
            }

            return cameras;
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException)
        {
            log.Warning("Couldn't read the cameras.", ex);
            return null;
        }
    }

    private bool ReadRule()
    {
        try
        {
            using var privacy = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy");
            using var camera = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Camera");

            // 2 is "force deny". AllowCamera 0 switches the camera off altogether.
            return privacy?.GetValue("LetAppsAccessCamera") is int deny && deny == 2 || camera?.GetValue("AllowCamera") is int allow && allow == 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            log.Warning("Couldn't read the camera rules.", ex);
            return false;
        }
    }

    private Access ReadAccess(RegistryKey root, string path)
    {
        try
        {
            using var key = root.OpenSubKey(path);
            return (key?.GetValue("Value") as string) switch
            {
                "Allow" => Access.Allowed,
                "Deny" => Access.Denied,
                _ => Access.Unknown,
            };
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            log.Warning("Couldn't read a camera privacy switch.", ex);
            return Access.Unknown;
        }
    }

    private List<CameraApp> ReadDeniedApps() => Each(ConsentKey, (name, key) =>
        name != DesktopApps && key.GetValue("Value") as string == "Deny" ? new CameraApp(name, CameraApps.NameOf(name)) : null);

    private List<string> ReadInUse() =>
        Each(ConsentKey, (name, key) => name != DesktopApps && IsInUse(key) ? CameraApps.NameOf(name) : null)
            .Concat(Each($@"{ConsentKey}\{DesktopApps}", (name, key) => IsInUse(key) ? CameraApps.ProgramName(name) : null))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>Windows sets the stop time to 0 while a program has the camera open.</summary>
    private static bool IsInUse(RegistryKey key) =>
        key.GetValue("LastUsedTimeStop") is long stop && stop == 0 && key.GetValue("LastUsedTimeStart") is long start && start != 0;

    private List<T> Each<T>(string path, Func<string, RegistryKey, T?> read)
        where T : class
    {
        var found = new List<T>();
        try
        {
            using var parent = Registry.CurrentUser.OpenSubKey(path);
            foreach (var name in parent?.GetSubKeyNames() ?? [])
            {
                using var key = parent!.OpenSubKey(name);
                if (key is not null && read(name, key) is { } item)
                {
                    found.Add(item);
                }
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            log.Warning("Couldn't read the apps' camera settings.", ex);
        }

        return found;
    }

    public bool SetForApps(bool allowed) => Write(ConsentKey, allowed);

    public bool SetForDesktopApps(bool allowed) => Write($@"{ConsentKey}\{DesktopApps}", allowed);

    public bool SetForApp(string id, bool allowed)
    {
        // Only an app Windows already lists can be changed, and an id can't climb out of the key.
        if (id.Length == 0 || id.Contains('\\') || id == DesktopApps)
        {
            return false;
        }

        using var parent = Registry.CurrentUser.OpenSubKey(ConsentKey);
        return parent?.GetSubKeyNames().Contains(id, StringComparer.Ordinal) == true && Write($@"{ConsentKey}\{id}", allowed);
    }

    private bool Write(string path, bool allowed)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(path);
            key.SetValue("Value", allowed ? "Allow" : "Deny", RegistryValueKind.String);
            log.Info($"Camera {(allowed ? "allowed" : "not allowed")} for {path[(path.LastIndexOf('\\') + 1)..]}.");
            return true;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            log.Warning("Couldn't change a camera privacy switch.", ex);
            return false;
        }
    }
}
