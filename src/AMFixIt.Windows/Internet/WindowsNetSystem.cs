using System.Management;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using AMFixIt.Core.Internet;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Sound;
using Microsoft.Win32;
using Windows.Devices.Radios;
using RadioState = AMFixIt.Core.Internet.RadioState;
using WinRadioState = Windows.Devices.Radios.RadioState;
using Windows.Networking.Connectivity;

namespace AMFixIt.Windows.Internet;

/// <summary>
/// Reads the connection from the PC outwards. Wi-Fi network names are never read, and addresses are only used to try
/// the router, never kept. The internet is tried the same way Windows tries it, with Microsoft's own test page.
/// </summary>
public sealed partial class WindowsNetSystem(IAppLog log) : INetSystem
{
    public const string WifiService = "WlanSvc";

    /// <summary>The page Windows itself loads to see whether there's internet. It always says exactly this.</summary>
    public const string TestPage = "http://www.msftconnecttest.com/connecttest.txt";

    public const string TestText = "Microsoft Connect Test";

    private const string TestName = "www.msftconnecttest.com";

    private const string ProxyKey = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";

    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

    public async Task<NetState> ReadAsync(CancellationToken stop = default)
    {
        var adapters = await Task.Run(ReadAdapters, stop).ConfigureAwait(false);
        if (adapters is null)
        {
            return new NetState([]) { AdaptersUnknown = true };
        }

        var state = new NetState(adapters.Select(a => a.Adapter).ToList())
        {
            WifiRadio = await ReadRadioAsync().ConfigureAwait(false),
            WifiService = ReadService(),
            SignalBars = ReadBars(),
            ProxyOn = ReadProxy(),
        };

        if (state.InUse is { Address: AddressKind.FromRouter or AddressKind.SetByHand } inUse)
        {
            var gateway = adapters.First(a => a.Adapter == inUse).Gateway;
            var router = gateway is null ? Task.FromResult<bool?>(null) : RouterAnswersAsync(gateway, stop);
            var names = NamesWorkAsync(stop);
            var internet = InternetAsync(stop);
            await Task.WhenAll(router, names, internet).ConfigureAwait(false);
            state = state with { RouterAnswers = await router.ConfigureAwait(false), NamesWork = await names.ConfigureAwait(false), Internet = await internet.ConfigureAwait(false) };
        }

        log.Info($"Connection: {string.Join(", ", state.Adapters.Select(a => $"{a.Kind}{(a.SwitchedOff ? " off" : "")}{(a.Connected ? $" connected {a.Address}" : "")}"))}; " +
                 $"Wi-Fi {state.WifiRadio}, service {state.WifiService}, {state.SignalBars?.ToString() ?? "no"} bars, router {Said(state.RouterAnswers)}, " +
                 $"names {Said(state.NamesWork)}, internet {state.Internet}, proxy {(state.ProxyOn ? "on" : "off")}.");
        return state;
    }

    private static string Said(bool? answer) => answer switch { true => "yes", false => "no", null => "not tried" };

    private List<(NetAdapter Adapter, IPAddress? Gateway)>? ReadAdapters()
    {
        try
        {
            var interfaces = NetworkInterface.GetAllNetworkInterfaces().ToDictionary(i => i.Id, StringComparer.OrdinalIgnoreCase);
            using var search = new ManagementObjectSearcher("SELECT GUID, PNPDeviceID, Name, ConfigManagerErrorCode FROM Win32_NetworkAdapter WHERE PhysicalAdapter = TRUE");
            var adapters = new List<(NetAdapter, IPAddress?)>();
            foreach (var found in search.Get().Cast<ManagementObject>())
            {
                using (found)
                {
                    var id = found["GUID"] as string ?? "";
                    var name = found["Name"] as string ?? "";
                    interfaces.TryGetValue(id, out var live);
                    var properties = live?.GetIPProperties();
                    var gateway = properties?.GatewayAddresses.Select(g => g.Address)
                        .FirstOrDefault(g => g.AddressFamily == AddressFamily.InterNetwork && !g.Equals(IPAddress.Any));
                    adapters.Add((new NetAdapter(id, found["PNPDeviceID"] as string ?? "", name, NetKinds.KindOf(name, live?.NetworkInterfaceType))
                    {
                        SwitchedOff = found["ConfigManagerErrorCode"] is uint code && code == 22,
                        Connected = live?.OperationalStatus == OperationalStatus.Up,
                        Address = properties is null ? AddressKind.None : AddressOf(properties),
                        HasRouter = gateway is not null,
                    }, gateway));
                }
            }

            return adapters;
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException or NetworkInformationException)
        {
            log.Warning("Couldn't read the network adapters.", ex);
            return null;
        }
    }

    private static AddressKind AddressOf(IPInterfaceProperties properties)
    {
        var addresses = properties.UnicastAddresses.Select(u => u.Address).Where(a => a.AddressFamily == AddressFamily.InterNetwork).ToList();
        if (addresses.Count == 0)
        {
            return AddressKind.None;
        }

        if (addresses.All(a => a.GetAddressBytes() is [169, 254, ..]))
        {
            return AddressKind.MadeUpByWindows;
        }

        try
        {
            return properties.GetIPv4Properties()?.IsDhcpEnabled == false ? AddressKind.SetByHand : AddressKind.FromRouter;
        }
        catch (NetworkInformationException)
        {
            return AddressKind.FromRouter;
        }
    }

    private async Task<RadioState> ReadRadioAsync()
    {
        try
        {
            return await WifiRadioAsync().ConfigureAwait(false) is { } radio
                ? radio.State == WinRadioState.On ? RadioState.On : RadioState.Off
                : RadioState.Unknown;
        }
        catch (Exception ex) when (ex is COMException or UnauthorizedAccessException or InvalidOperationException)
        {
            log.Warning("Couldn't read whether Wi-Fi is on.", ex);
            return RadioState.Unknown;
        }
    }

    private static async Task<Radio?> WifiRadioAsync() =>
        (await Radio.GetRadiosAsync()).FirstOrDefault(r => r.Kind == RadioKind.WiFi);

    public async Task<bool> SetWifiAsync(bool on)
    {
        try
        {
            if (await Radio.RequestAccessAsync() != RadioAccessStatus.Allowed || await WifiRadioAsync().ConfigureAwait(false) is not { } radio)
            {
                log.Warning("Windows didn't let the app switch Wi-Fi.");
                return false;
            }

            var result = await radio.SetStateAsync(on ? WinRadioState.On : WinRadioState.Off);
            log.Info($"Switched Wi-Fi {(on ? "on" : "off")}: {result}.");
            return result == RadioAccessStatus.Allowed;
        }
        catch (Exception ex) when (ex is COMException or UnauthorizedAccessException or InvalidOperationException)
        {
            log.Warning("Couldn't switch Wi-Fi.", ex);
            return false;
        }
    }

    private int? ReadBars()
    {
        try
        {
            return NetworkInformation.GetConnectionProfiles()
                .Where(p => p.IsWlanConnectionProfile && p.GetNetworkConnectivityLevel() != NetworkConnectivityLevel.None)
                .Select(p => p.GetSignalBars())
                .FirstOrDefault(b => b is not null) is { } bars ? bars : null;
        }
        catch (Exception ex) when (ex is COMException or UnauthorizedAccessException)
        {
            log.Warning("Couldn't read the Wi-Fi signal.", ex);
            return null;
        }
    }

    private ServiceState ReadService()
    {
        try
        {
            using var service = new ServiceController(WifiService);
            return service.Status == ServiceControllerStatus.Running ? ServiceState.Running : ServiceState.Stopped;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Windows without Wi-Fi parts, such as a server, has no such service.
            log.Warning("Couldn't read whether the Wi-Fi service is running.", ex);
            return ServiceState.Unknown;
        }
    }

    private static async Task<bool?> RouterAnswersAsync(IPAddress gateway, CancellationToken stop)
    {
        using var ping = new Ping();
        for (var i = 0; i < 2 && !stop.IsCancellationRequested; i++)
        {
            try
            {
                if ((await ping.SendPingAsync(gateway, TimeSpan.FromSeconds(2), cancellationToken: stop).ConfigureAwait(false)).Status == IPStatus.Success)
                {
                    return true;
                }
            }
            catch (PingException)
            {
                return null;
            }
        }

        return false;
    }

    private static async Task<bool?> NamesWorkAsync(CancellationToken stop)
    {
        using var wait = CancellationTokenSource.CreateLinkedTokenSource(stop);
        wait.CancelAfter(Wait);
        try
        {
            return (await Dns.GetHostAddressesAsync(TestName, wait.Token).ConfigureAwait(false)).Length > 0;
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException && !stop.IsCancellationRequested)
        {
            return false;
        }
    }

    private async Task<InternetResult> InternetAsync(CancellationToken stop)
    {
        // Through the same proxy settings as the person's browser, so a broken proxy shows up here too.
        using var handler = new HttpClientHandler { AllowAutoRedirect = false };
        using var client = new HttpClient(handler) { Timeout = Wait };
        try
        {
            using var answer = await client.GetAsync(TestPage, stop).ConfigureAwait(false);
            var text = await answer.Content.ReadAsStringAsync(stop).ConfigureAwait(false);
            return answer.IsSuccessStatusCode && text.Trim() == TestText ? InternetResult.Works : InternetResult.SignInPage;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !stop.IsCancellationRequested)
        {
            log.Info($"The internet test page didn't answer: {ex.GetType().Name}.");
            return InternetResult.NoAnswer;
        }
    }

    private bool ReadProxy()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(ProxyKey);
            return key?.GetValue("ProxyEnable") is int on && on != 0 && key.GetValue("ProxyServer") is string { Length: > 0 };
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            log.Warning("Couldn't read the proxy setting.", ex);
            return false;
        }
    }

    public bool SetProxy(bool on)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(ProxyKey, writable: true);
            if (key is null)
            {
                return false;
            }

            key.SetValue("ProxyEnable", on ? 1 : 0, RegistryValueKind.DWord);

            // Tells browsers and Windows the setting changed, as Settings does.
            InternetSetOption(IntPtr.Zero, 39, IntPtr.Zero, 0);
            InternetSetOption(IntPtr.Zero, 37, IntPtr.Zero, 0);
            log.Info($"Proxy server turned {(on ? "on" : "off")}.");
            return true;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            log.Warning("Couldn't change the proxy setting.", ex);
            return false;
        }
    }

    public bool ForgetSavedAddresses()
    {
        var done = DnsFlushResolverCache();
        log.Info(done ? "Windows forgot the website addresses it had saved." : "Windows didn't forget its saved website addresses.");
        return done;
    }

    // The same function "ipconfig /flushdns" calls. It needs no administrator rights.
    [LibraryImport("dnsapi.dll", EntryPoint = "DnsFlushResolverCache")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DnsFlushResolverCache();

    [LibraryImport("wininet.dll", EntryPoint = "InternetSetOptionW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool InternetSetOption(IntPtr internet, int option, IntPtr buffer, int length);
}
