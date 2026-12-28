namespace AMFixIt.Core.Internet;

/// <summary>Everything the Wi-Fi and internet checks say. Kept together so the wording tests read all of it.</summary>
public static class NetText
{
    public const string Heading = "No Wi-Fi or internet";

    public const string Checking = "Checking your connection. This can take up to half a minute.";

    public const string CouldntRead = "Windows didn't answer when asked about its network, so nothing could be checked. Click Check again in a moment.";

    public const string TryIt = "Open a web page to make sure.";

    // Adapters.
    public const string AdaptersTitle = "Wi-Fi and network sockets";

    public const string AdaptersUnknown = "Windows didn't list its network adapters, so they couldn't be checked.";

    public const string NoAdapters = "Windows can't find any Wi-Fi or network cable socket on this PC.";

    public const string NoAdaptersHandOff =
        "Restart the PC. If it still can't find one, the Wi-Fi driver may be missing: AM Update can look for one, or use the support page of the company that made your PC. A USB Wi-Fi adapter also works.";

    public static string AdaptersFine(bool wifi, bool cable) => (wifi, cable) switch
    {
        (true, true) => "This PC has Wi-Fi and a network cable socket.",
        (true, false) => "This PC has Wi-Fi.",
        _ => "This PC has a network cable socket.",
    };

    public static string SwitchedOff(string name) => $"{name} is switched off in Windows, so it can't connect.";

    public static string SwitchOnFix => "Switch it on";

    public static string SwitchOnWhatChanges(string name) => $"AM Fix It will switch {name} back on. Windows will ask for permission first.";

    // Wi-Fi.
    public const string WifiTitle = "Wi-Fi";

    public const string WifiOff = "Wi-Fi is switched off on this PC. Airplane mode or the Wi-Fi button on the keyboard does this.";

    public const string WifiOnFix = "Switch Wi-Fi on";

    public const string WifiOnWhatChanges = "AM Fix It will switch Wi-Fi on, the same as the Wi-Fi button in the taskbar. You can undo this afterwards.";

    public const string WifiOffHandOff = "If it won't stay on, look for a Wi-Fi switch or key on the PC, often marked with an aeroplane or a mast.";

    public const string NotJoined = "Wi-Fi is on but isn't joined to a network.";

    public const string NotJoinedHandOff =
        "Click Show Wi-Fi networks, choose yours and type its password. The name and password are usually on a sticker on the router. If yours isn't listed, the router may be off or too far away.";

    public static string Joined(int? bars) => bars switch
    {
        null => "Joined to a Wi-Fi network.",
        1 => "Joined to a Wi-Fi network, with 1 bar of signal out of 5.",
        _ => $"Joined to a Wi-Fi network, with {bars} bars of signal out of 5.",
    };

    public const string Weak = "Joined to a Wi-Fi network, but the signal is very weak, which makes pages slow or stop loading.";

    public const string WeakHandOff = "Move closer to the router, or move the router somewhere higher and more open. Thick walls and mirrors block Wi-Fi.";

    public const string ServiceTitle = "Windows' Wi-Fi service";

    public const string ServiceStopped = "It has stopped, so Wi-Fi can't find or join networks.";

    public const string ServiceRunning = "It's running.";

    public const string ServiceUnknown = "Windows didn't say whether it's running.";

    public const string ServiceFix = "Restart it";

    public const string ServiceWhatChanges = "AM Fix It will restart Windows' Wi-Fi service. Windows will ask for permission first.";

    // Cable.
    public const string CableTitle = "Network cable";

    public const string NoCable = "Nothing is plugged into the network cable socket, or what it's plugged into is switched off.";

    public const string NoCableHandOff = "Check both ends of the cable click into place and that the router is on. A light usually shows by the socket when it's working.";

    // Address.
    public const string AddressTitle = "Network address";

    public const string AddressFine = "The router gave this PC an address.";

    public const string AddressByHand = "Someone has typed in this PC's network address. That's fine if it's right.";

    public const string NoAddress = "The router didn't give this PC an address, so it can't reach anything.";

    public const string RenewFix = "Ask again";

    public const string RenewWhatChanges = "AM Fix It will ask the router for an address again. The connection may drop for a few seconds. Windows will ask for permission first.";

    public const string AddressByHandHandOff =
        "If this PC moved house or the router changed, the typed address may be wrong. In Settings > Network & internet, open the connection, and set IP assignment to Automatic.";

    // Router.
    public const string RouterTitle = "Your router";

    public const string RouterAnswers = "It answered.";

    public const string RouterSilent = "This PC is connected but the router didn't answer.";

    public const string RouterHandOff =
        "Switch the router off at the wall, wait 30 seconds and switch it on again. It takes a few minutes to come back.";

    public const string RouterUnknown = "AM Fix It couldn't try the router.";

    // Names.
    public const string NamesTitle = "Looking up websites";

    public const string NamesBroken = "Website names can't be looked up, so pages won't load even though the connection is there.";

    public const string ForgetFix = "Look them up again";

    public const string ForgetWhatChanges = "AM Fix It will make Windows forget the website addresses it has remembered, so it looks them up afresh. Nothing else changes.";

    // Proxy.
    public const string ProxyTitle = "Proxy server";

    public const string ProxyFine = "A proxy server is set up and the internet works through it.";

    public const string ProxyBroken =
        "Web traffic is set to go through a proxy server, and that isn't working. Workplaces use these, and so does some unwanted software. At home it's usually not needed.";

    public const string ProxyFix = "Stop using it";

    public const string ProxyWhatChanges = "AM Fix It will turn off \"Use a proxy server\" in Settings. The server's details are kept, and you can undo this afterwards.";

    // Internet.
    public const string InternetTitle = "The internet";

    public const string InternetWorks = "AM Fix It reached the internet.";

    public const string SignInPage = "This network wants you to sign in or accept its terms first, as hotels, cafés and trains often do.";

    public const string SignInHandOff = "Click Open the sign-in page and follow what it says.";

    public const string NoInternet = "The router answers, but the internet doesn't. The fault is usually with the router's line or the internet provider.";

    public const string NoInternetHandOff =
        "Switch the router off at the wall for 30 seconds. If its internet light stays red or off, check your provider's website on a phone for problems in your area, or call them.";

    public const string InternetUnknown = "AM Fix It couldn't try the internet.";

    // Extra buttons.
    public const string ShowNetworks = "Show Wi-Fi networks";

    public const string ShowNetworksAddress = "ms-availablenetworks:";

    public const string OpenSignIn = "Open the sign-in page";

    public const string NetworkSettings = "Open network settings";

    public const string NetworkSettingsAddress = "ms-settings:network-status";

    // What Undo will put back.
    public const string WifiTurnedOn = "Wi-Fi was switched on.";

    public const string ProxyTurnedOff = "The proxy server was turned off.";
}
