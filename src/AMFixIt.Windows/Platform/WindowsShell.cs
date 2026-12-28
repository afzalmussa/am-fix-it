using System.Diagnostics;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Platform;

namespace AMFixIt.Windows.Platform;

/// <summary>Opens folders in File Explorer, files in their usual program and websites in the browser.</summary>
public sealed class WindowsShell(IAppLog log) : IShell
{
    public void OpenFolder(string path) => Start("explorer.exe", path);

    public void OpenFile(string path) => Start(path);

    public void OpenWebsite(string address)
    {
        if (address.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            Start(address);
        }
    }

    public void OpenSettings(string address)
    {
        if (address.StartsWith("ms-settings:", StringComparison.OrdinalIgnoreCase) || address.Equals("ms-availablenetworks:", StringComparison.OrdinalIgnoreCase)
            || address.Equals("microsoft.windows.camera:", StringComparison.OrdinalIgnoreCase))
        {
            Start(address);
        }
    }

    public void OpenSignInPage() => Start("http://www.msftconnecttest.com/redirect");

    public void OpenDeviceManager() => Start(InSystem("devmgmt.msc"));

    private static string InSystem(string file) => Path.Combine(Environment.SystemDirectory, file);

    private bool Start(string target, params string[] arguments)
    {
        try
        {
            var start = new ProcessStartInfo(target) { UseShellExecute = true };
            foreach (var argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }

            using var _ = Process.Start(start);
            return true;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            log.Warning($"Couldn't open {target} {string.Join(' ', arguments)}.", ex);
            return false;
        }
    }
}
