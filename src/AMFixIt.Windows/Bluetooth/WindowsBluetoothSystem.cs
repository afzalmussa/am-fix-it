using System.Management;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using AMFixIt.Core.Bluetooth;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Sound;
using Windows.Devices.Enumeration;
using Windows.Devices.Radios;
using RadioState = AMFixIt.Core.Internet.RadioState;
using WinRadioState = Windows.Devices.Radios.RadioState;

namespace AMFixIt.Windows.Bluetooth;

/// <summary>
/// Reads the PC's Bluetooth from Device Manager, whether it's on from Windows' radio switch, and the paired devices
/// from Windows' device list. Nothing is paired or removed here: that stays in Settings.
/// </summary>
public sealed class WindowsBluetoothSystem(IAppLog log) : IBluetoothSystem
{
    public const string Service = "bthserv";

    // Windows' protocol ids for classic Bluetooth and Bluetooth Low Energy devices.
    private const string Classic = "{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}";
    private const string LowEnergy = "{bb7bb05e-5972-42b5-94fc-76eaa7084d49}";
    private const string IsConnected = "System.Devices.Aep.IsConnected";

    public async Task<BluetoothState> ReadAsync(CancellationToken stop = default)
    {
        var adapters = await Task.Run(ReadAdapters, stop).ConfigureAwait(false);
        var state = new BluetoothState(adapters ?? [], await ReadPairedAsync().ConfigureAwait(false))
        {
            AdaptersUnknown = adapters is null,
            Radio = await ReadRadioAsync().ConfigureAwait(false),
            Service = ReadService(),
        };
        log.Info($"Bluetooth: {state.Adapters.Count} adapters ({string.Join(", ", state.Adapters.Select(a => $"code {a.ProblemCode}"))}), radio {state.Radio}, " +
                 $"service {state.Service}, {state.Paired.Count} paired, {state.Paired.Count(d => d.Connected)} connected.");
        return state;
    }

    private List<BluetoothAdapter>? ReadAdapters()
    {
        try
        {
            using var search = new ManagementObjectSearcher("SELECT PNPDeviceID, Name, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE PNPClass = 'Bluetooth'");
            var adapters = new List<BluetoothAdapter>();
            foreach (var found in search.Get().Cast<ManagementObject>())
            {
                using (found)
                {
                    // Paired devices and Windows' own Bluetooth services sit in the same class with ids starting BTH.
                    // The PC's own Bluetooth part has a USB or PCI id.
                    var id = found["PNPDeviceID"] as string ?? "";
                    if (id.Length == 0 || id.StartsWith("BTH", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    adapters.Add(new BluetoothAdapter(id, found["Name"] as string ?? "Bluetooth", found["ConfigManagerErrorCode"] is uint code ? (int)code : 0));
                }
            }

            return adapters;
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException)
        {
            log.Warning("Couldn't read the Bluetooth adapters.", ex);
            return null;
        }
    }

    private async Task<List<PairedDevice>> ReadPairedAsync()
    {
        var paired = new List<PairedDevice>();
        try
        {
            foreach (var protocol in new[] { Classic, LowEnergy })
            {
                var query = $"System.Devices.Aep.ProtocolId:=\"{protocol}\" AND System.Devices.Aep.IsPaired:=System.StructuredQueryType.Boolean#True";
                var found = await DeviceInformation.FindAllAsync(query, [IsConnected], DeviceInformationKind.AssociationEndpoint);
                paired.AddRange(found.Select(d => new PairedDevice(d.Name.Length > 0 ? d.Name : "Bluetooth device", d.Properties.TryGetValue(IsConnected, out var on) && on is true)));
            }
        }
        catch (Exception ex) when (ex is COMException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            log.Warning("Couldn't read the paired Bluetooth devices.", ex);
        }

        // A device that does both kinds shows up twice under the same name.
        return paired.GroupBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First() with { Connected = g.Any(d => d.Connected) })
            .ToList();
    }

    private async Task<RadioState> ReadRadioAsync()
    {
        try
        {
            return await RadioAsync().ConfigureAwait(false) is { } radio
                ? radio.State == WinRadioState.On ? RadioState.On : RadioState.Off
                : RadioState.Unknown;
        }
        catch (Exception ex) when (ex is COMException or UnauthorizedAccessException or InvalidOperationException)
        {
            log.Warning("Couldn't read whether Bluetooth is on.", ex);
            return RadioState.Unknown;
        }
    }

    private static async Task<Radio?> RadioAsync() =>
        (await Radio.GetRadiosAsync()).FirstOrDefault(r => r.Kind == RadioKind.Bluetooth);

    public async Task<bool> SetRadioAsync(bool on)
    {
        try
        {
            if (await Radio.RequestAccessAsync() != RadioAccessStatus.Allowed || await RadioAsync().ConfigureAwait(false) is not { } radio)
            {
                log.Warning("Windows didn't let the app switch Bluetooth.");
                return false;
            }

            var result = await radio.SetStateAsync(on ? WinRadioState.On : WinRadioState.Off);
            log.Info($"Switched Bluetooth {(on ? "on" : "off")}: {result}.");
            return result == RadioAccessStatus.Allowed;
        }
        catch (Exception ex) when (ex is COMException or UnauthorizedAccessException or InvalidOperationException)
        {
            log.Warning("Couldn't switch Bluetooth.", ex);
            return false;
        }
    }

    private ServiceState ReadService()
    {
        try
        {
            using var service = new ServiceController(Service);
            return service.Status == ServiceControllerStatus.Running ? ServiceState.Running : ServiceState.Stopped;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            log.Warning("Couldn't read whether the Bluetooth service is running.", ex);
            return ServiceState.Unknown;
        }
    }
}
