using System.Management;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Windows.Printing;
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
        { Kind: FixKind.RestartPrintService } => RestartPrinting(clearQueue: false),
        { Kind: FixKind.ClearPrintQueue } => RestartPrinting(clearQueue: true),
        { Kind: FixKind.ResumePrinter, Target: { } name } => WithPrinter(name, printer => Number(printer.InvokeMethod("Resume", null)) == 0, "Carried on printing"),
        { Kind: FixKind.UsePrinterOnline, Target: { } name } => WithPrinter(name, printer =>
        {
            printer["WorkOffline"] = false;
            printer.Put();
            return true;
        }, "Turned off offline mode"),
        _ => FixOutcome.Failed,
    };

    /// <summary>
    /// Restarts the print service, deleting what's waiting first if asked. Every document is in Windows' spool folder
    /// while the service is stopped, so deleting those files is the only way to clear a document that won't cancel.
    /// </summary>
    private FixOutcome RestartPrinting(bool clearQueue)
    {
        using var service = new ServiceController(WindowsPrinterSystem.PrintService);
        try
        {
            Stop(service);
            if (clearQueue)
            {
                var deleted = 0;
                foreach (var file in Directory.EnumerateFiles(SpoolFolder()).Where(f => Path.GetExtension(f).ToUpperInvariant() is ".SPL" or ".SHD"))
                {
                    try
                    {
                        File.Delete(file);
                        deleted++;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        log.Warning("Couldn't delete one waiting document.", ex);
                    }
                }

                log.Info($"Deleted {deleted} files of waiting documents.");
            }

            Start(service);
            log.Info("Restarted the print service.");
            return FixOutcome.Done;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ServiceProcess.TimeoutException or System.ComponentModel.Win32Exception or IOException or UnauthorizedAccessException)
        {
            log.Error("Couldn't restart the print service.", ex);

            // Whatever happened, printing mustn't be left switched off.
            try
            {
                Start(service);
            }
            catch (Exception again) when (again is InvalidOperationException or System.ServiceProcess.TimeoutException or System.ComponentModel.Win32Exception)
            {
                log.Error("The print service didn't start again.", again);
            }

            return FixOutcome.Failed;
        }
    }

    /// <summary>The folder Windows keeps waiting documents in. Never anything the request names.</summary>
    private static string SpoolFolder() => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "spool", "PRINTERS");

    /// <summary>Finds the printer by reading every printer's name, so a name sent from the other copy can't change the query.</summary>
    private FixOutcome WithPrinter(string name, Func<ManagementObject, bool> change, string done)
    {
        try
        {
            using var search = new ManagementObjectSearcher("SELECT * FROM Win32_Printer");
            foreach (var printer in search.Get().Cast<ManagementObject>())
            {
                using (printer)
                {
                    if (string.Equals(printer["Name"] as string, name, StringComparison.Ordinal))
                    {
                        if (!change(printer))
                        {
                            log.Error("Windows wouldn't change the printer.");
                            return FixOutcome.Failed;
                        }

                        log.Info($"{done}.");
                        return FixOutcome.Done;
                    }
                }
            }

            log.Error("Refused: that printer isn't on this PC.");
            return FixOutcome.Failed;
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException)
        {
            log.Error("Couldn't change the printer.", ex);
            return FixOutcome.Failed;
        }
    }

    private static long Number(object? value) => value is IConvertible number ? number.ToInt64(null) : -1;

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
