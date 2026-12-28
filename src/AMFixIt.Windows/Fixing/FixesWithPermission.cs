using System.Management;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Windows.Sound;

namespace AMFixIt.Windows.Fixing;

/// <summary>
/// The fixes that need administrator rights. This runs in the copy that has them, so it trusts nothing it's sent: the
/// kind of fix must be on the list, and a device must exist and be the right kind before it's touched.
/// </summary>
internal sealed partial class FixesWithPermission(IAppLog log)
{
    private static readonly TimeSpan ServiceWait = TimeSpan.FromSeconds(30);

    public FixOutcome Run(PermissionRequest request) => request switch
    {
        { Kind: FixKind.RestartSoundService } => RestartSound(),
        { Kind: FixKind.SwitchOnDevice, Target: { } id } => SwitchOn(id, "MEDIA"),
        _ => FixOutcome.Failed,
    };

    private FixOutcome RestartSound()
    {
        // The sound service depends on the endpoint service, so it's stopped first and started last.
        using var sound = new ServiceController(WindowsSoundSystem.SoundService);
        using var endpoints = new ServiceController(WindowsSoundSystem.EndpointService);
        try
        {
            Stop(sound);
            Stop(endpoints);
            Start(endpoints);
            Start(sound);
            log.Info("Restarted the sound services.");
            return FixOutcome.Done;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ServiceProcess.TimeoutException or System.ComponentModel.Win32Exception)
        {
            log.Error("Couldn't restart the sound services.", ex);
            return FixOutcome.Failed;
        }
    }

    private static void Stop(ServiceController service)
    {
        service.Refresh();
        if (service.Status != ServiceControllerStatus.Stopped)
        {
            service.Stop(stopDependentServices: true);
            service.WaitForStatus(ServiceControllerStatus.Stopped, ServiceWait);
        }
    }

    private static void Start(ServiceController service)
    {
        service.Refresh();
        if (service.Status != ServiceControllerStatus.Running)
        {
            service.Start();
            service.WaitForStatus(ServiceControllerStatus.Running, ServiceWait);
        }
    }

    private FixOutcome SwitchOn(string id, string deviceClass)
    {
        if (!IsDevice(id, deviceClass))
        {
            log.Error($"Refused to switch on {id}: it isn't a {deviceClass} device on this PC.");
            return FixOutcome.Failed;
        }

        var found = LocateDevNode(out var node, id, 0);
        var result = found == 0 ? EnableDevNode(node, 0) : found;
        if (result != 0)
        {
            log.Error($"Windows wouldn't switch on {id} (result {result}).");
            return FixOutcome.Failed;
        }

        log.Info($"Switched on {id}.");
        return FixOutcome.Done;
    }

    private bool IsDevice(string id, string deviceClass)
    {
        // Ids only ever contain letters, numbers and a few symbols. Anything else isn't a device id.
        if (id.Length is 0 or > 400 || id.Any(c => char.IsControl(c) || c is '\'' or '"'))
        {
            return false;
        }

        try
        {
            using var search = new ManagementObjectSearcher($"SELECT PNPClass FROM Win32_PnPEntity WHERE PNPDeviceID = '{id.Replace(@"\", @"\\")}'");
            return search.Get().Cast<ManagementObject>().Any(d => string.Equals(d["PNPClass"] as string, deviceClass, StringComparison.OrdinalIgnoreCase));
        }
        catch (ManagementException ex)
        {
            log.Warning("Couldn't look the device up.", ex);
            return false;
        }
    }

    // Device Manager's own functions, from cfgmgr32.h.
    [LibraryImport("cfgmgr32.dll", EntryPoint = "CM_Locate_DevNodeW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int LocateDevNode(out uint node, string id, uint flags);

    [LibraryImport("cfgmgr32.dll", EntryPoint = "CM_Enable_DevNode")]
    private static partial int EnableDevNode(uint node, uint flags);
}
