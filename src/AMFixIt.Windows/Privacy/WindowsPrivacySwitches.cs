using AMFixIt.Core.Camera;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Privacy;
using Microsoft.Win32;

namespace AMFixIt.Windows.Privacy;

/// <summary>
/// One of Settings > Privacy &amp; security's pages, read from the same registry values Settings uses. Programs are kept
/// by name only, never by their full path.
/// </summary>
/// <param name="capability">Windows' name for the page, such as "microphone".</param>
/// <param name="policy">The organisation rule for it, such as "LetAppsAccessMicrophone".</param>
public sealed class WindowsPrivacySwitches(string capability, string policy, IAppLog log) : IPrivacySwitches
{
    public const string ConsentStore = @"SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore";

    public const string Microphone = "microphone";

    public const string MicrophonePolicy = "LetAppsAccessMicrophone";

    private const string DesktopApps = "NonPackaged";

    public static string KeyFor(string capability) => $@"{ConsentStore}\{capability}";

    private string Key => KeyFor(capability);

    public PrivacyState Read() => new()
    {
        BlockedByRule = ReadRule(),
        ForPc = ReadAccess(Registry.LocalMachine, Key),
        ForApps = ReadAccess(Registry.CurrentUser, Key),
        ForDesktopApps = ReadAccess(Registry.CurrentUser, $@"{Key}\{DesktopApps}"),
        DeniedApps = Each(Key, (name, key) => name != DesktopApps && key.GetValue("Value") as string == "Deny" ? new CameraApp(name, CameraApps.NameOf(name)) : null),
        InUseBy = Each(Key, (name, key) => name != DesktopApps && IsInUse(key) ? CameraApps.NameOf(name) : null)
            .Concat(Each($@"{Key}\{DesktopApps}", (name, key) => IsInUse(key) ? CameraApps.ProgramName(name) : null))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList(),
    };

    private bool ReadRule()
    {
        try
        {
            // 2 is "force deny".
            using var privacy = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\AppPrivacy");
            return privacy?.GetValue(policy) is int deny && deny == 2;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            log.Warning($"Couldn't read the {capability} rules.", ex);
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
            log.Warning($"Couldn't read a {capability} privacy switch.", ex);
            return Access.Unknown;
        }
    }

    /// <summary>Windows sets the stop time to 0 while a program has it open.</summary>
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
            log.Warning($"Couldn't read the apps' {capability} settings.", ex);
        }

        return found;
    }

    public bool SetForApps(bool allowed) => Write(Key, allowed);

    public bool SetForDesktopApps(bool allowed) => Write($@"{Key}\{DesktopApps}", allowed);

    public bool SetForApp(string id, bool allowed)
    {
        // Only an app Windows already lists can be changed, and an id can't climb out of the key.
        if (id.Length == 0 || id.Contains('\\') || id == DesktopApps)
        {
            return false;
        }

        using var parent = Registry.CurrentUser.OpenSubKey(Key);
        return parent?.GetSubKeyNames().Contains(id, StringComparer.Ordinal) == true && Write($@"{Key}\{id}", allowed);
    }

    private bool Write(string path, bool allowed)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(path);
            key.SetValue("Value", allowed ? "Allow" : "Deny", RegistryValueKind.String);
            log.Info($"{capability} {(allowed ? "allowed" : "not allowed")} for {path[(path.LastIndexOf('\\') + 1)..]}.");
            return true;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            log.Warning($"Couldn't change a {capability} privacy switch.", ex);
            return false;
        }
    }
}
