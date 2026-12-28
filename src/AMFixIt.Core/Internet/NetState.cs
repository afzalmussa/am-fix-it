using System.Net.NetworkInformation;
using System.Text.Json.Serialization;
using AMFixIt.Core.Sound;

namespace AMFixIt.Core.Internet;

public enum AdapterKind
{
    WiFi,

    /// <summary>A network cable socket.</summary>
    Cable,

    /// <summary>Bluetooth networking, phone tethering, VPNs and the like. Not checked.</summary>
    Other,
}

/// <summary>How the connection got its network address.</summary>
public enum AddressKind
{
    /// <summary>No address at all.</summary>
    None,

    /// <summary>Given by the router, which is how almost every home works.</summary>
    FromRouter,

    /// <summary>Typed in by someone. Fine if it's right, but a common cause of no internet after a move or a new router.</summary>
    SetByHand,

    /// <summary>Made up by Windows (169.254...) because the router didn't answer when asked for one.</summary>
    MadeUpByWindows,
}

public enum RadioState
{
    On,
    Off,

    /// <summary>No Wi-Fi radio was found, or Windows didn't say.</summary>
    Unknown,
}

/// <summary>What happened when the app tried to reach the internet the same way Windows does.</summary>
public enum InternetResult
{
    Works,

    /// <summary>Something answered, but not the internet: usually a hotel's, café's or train's sign-in page.</summary>
    SignInPage,

    NoAnswer,

    /// <summary>Not tried, because there's no connection to try it on.</summary>
    NotTried,
}

/// <summary>
/// One network adapter. Nothing personal is kept: no network names, no addresses, only what kind of address it has.
/// </summary>
/// <param name="Id">Windows' id for the connection, used to ask for a new address.</param>
/// <param name="DeviceId">The Device Manager id, used to switch it on.</param>
public sealed record NetAdapter(string Id, string DeviceId, string Name, AdapterKind Kind)
{
    /// <summary>Switched off in Device Manager or Network Connections. Windows treats both the same.</summary>
    public bool SwitchedOff { get; init; }

    /// <summary>Plugged in or joined to a Wi-Fi network.</summary>
    public bool Connected { get; init; }

    public AddressKind Address { get; init; }

    public bool HasRouter { get; init; }
}

/// <summary>Everything the internet checks look at, and what goes into a support file.</summary>
public sealed record NetState(IReadOnlyList<NetAdapter> Adapters)
{
    /// <summary>Windows didn't answer when asked for its adapters.</summary>
    public bool AdaptersUnknown { get; init; }

    public RadioState WifiRadio { get; init; } = RadioState.Unknown;

    public ServiceState WifiService { get; init; } = ServiceState.Unknown;

    /// <summary>Wi-Fi signal from 0 to 5 bars, as the taskbar shows it, when connected by Wi-Fi.</summary>
    public int? SignalBars { get; init; }

    /// <summary>Whether the router answered. Null if it wasn't tried.</summary>
    public bool? RouterAnswers { get; init; }

    /// <summary>Whether website names could be looked up. Null if it wasn't tried.</summary>
    public bool? NamesWork { get; init; }

    public InternetResult Internet { get; init; } = InternetResult.NotTried;

    /// <summary>Web traffic is set to go through a proxy server typed into Settings.</summary>
    public bool ProxyOn { get; init; }

    /// <summary>
    /// The connection the checks look at: one that has a router, as that's where Windows sends traffic, and then a cable
    /// before Wi-Fi, as Windows itself prefers it.
    /// </summary>
    [JsonIgnore]
    public NetAdapter? InUse => Adapters.Where(a => a.Connected && a.Kind != AdapterKind.Other)
        .OrderByDescending(a => a.HasRouter)
        .ThenBy(a => a.Kind == AdapterKind.Cable ? 0 : 1)
        .FirstOrDefault();

    [JsonIgnore]
    public IEnumerable<NetAdapter> Real => Adapters.Where(a => a.Kind != AdapterKind.Other);
}

/// <summary>Reads and changes Windows' network settings. Behind an interface so the checks can be tested without a network.</summary>
public interface INetSystem
{
    Task<NetState> ReadAsync(CancellationToken stop = default);

    Task<bool> SetWifiAsync(bool on);

    bool ForgetSavedAddresses();

    bool SetProxy(bool on);
}

public static class NetKinds
{
    private static readonly string[] WifiWords = ["Wi-Fi", "WiFi", "Wireless", "WLAN", "802.11"];

    private static readonly string[] OtherWords = ["Bluetooth", "Virtual", "VPN", "TAP-", "Remote NDIS", "Mobile Broadband", "WAN Miniport", "Loopback"];

    public static AdapterKind KindOf(string name, NetworkInterfaceType? type)
    {
        if (OtherWords.Any(w => name.Contains(w, StringComparison.OrdinalIgnoreCase)))
        {
            return AdapterKind.Other;
        }

        return type switch
        {
            NetworkInterfaceType.Wireless80211 => AdapterKind.WiFi,
            NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet or NetworkInterfaceType.FastEthernetT or NetworkInterfaceType.FastEthernetFx
                => WifiWords.Any(w => name.Contains(w, StringComparison.OrdinalIgnoreCase)) ? AdapterKind.WiFi : AdapterKind.Cable,

            // A switched-off adapter isn't listed by Windows' network functions, so only its name says what it is.
            null => WifiWords.Any(w => name.Contains(w, StringComparison.OrdinalIgnoreCase)) ? AdapterKind.WiFi : AdapterKind.Cable,
            _ => AdapterKind.Other,
        };
    }
}
