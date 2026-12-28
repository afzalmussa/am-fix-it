using AMFixIt.Core.Fixing;
using AMFixIt.Core.Sound;

namespace AMFixIt.Core.Internet;

/// <summary>
/// Works along the connection from the PC outwards: the adapter, Wi-Fi, the address, the router, looking up names, and
/// the internet. It stops at the first link that's broken, because everything after it fails too and would only bury the
/// cause.
/// </summary>
public static class NetChecker
{
    public const string AdaptersId = "net.adapters";
    public const string ServiceId = "net.wifiservice";
    public const string WifiId = "net.wifi";
    public const string CableId = "net.cable";
    public const string AddressId = "net.address";
    public const string RouterId = "net.router";
    public const string NamesId = "net.names";
    public const string ProxyId = "net.proxy";
    public const string InternetId = "net.internet";

    /// <summary>One bar or fewer counts as weak.</summary>
    public const int WeakBars = 1;

    public static IReadOnlyList<Finding> Check(NetState state)
    {
        var found = new List<Finding>();
        if (state.AdaptersUnknown)
        {
            found.Add(new Finding(AdaptersId, CheckState.CantTell, NetText.AdaptersTitle, NetText.AdaptersUnknown));
            return found;
        }

        var real = state.Real.ToList();
        if (real.Count == 0)
        {
            found.Add(new Finding(AdaptersId, CheckState.Problem, NetText.AdaptersTitle, NetText.NoAdapters, HandOff: NetText.NoAdaptersHandOff));
            return found;
        }

        var inUse = state.InUse;
        var wifi = real.FirstOrDefault(a => a is { Kind: AdapterKind.WiFi, SwitchedOff: false });

        // A switched-off adapter only matters when nothing else is connected: someone on a cable may turn Wi-Fi off on purpose.
        if (inUse is null && wifi is null && real.FirstOrDefault(a => a.SwitchedOff) is { } off)
        {
            // Wi-Fi first, as that's what most people mean.
            off = real.Where(a => a.SwitchedOff).OrderBy(a => a.Kind == AdapterKind.WiFi ? 0 : 1).First();
            found.Add(new Finding(AdaptersId, CheckState.Problem, NetText.AdaptersTitle, NetText.SwitchedOff(off.Name),
                new FixOffer(FixKind.SwitchOnDevice, off.DeviceId, NetText.SwitchOnFix, NetText.SwitchOnWhatChanges(off.Name), NeedsPermission: true)));
            return found;
        }

        found.Add(new Finding(AdaptersId, CheckState.Fine, NetText.AdaptersTitle,
            NetText.AdaptersFine(real.Any(a => a.Kind == AdapterKind.WiFi), real.Any(a => a.Kind == AdapterKind.Cable))));

        if (wifi is not null)
        {
            found.Add(Service(state));
        }

        if (inUse is null)
        {
            found.Add(NotConnected(state, wifi));
            return found;
        }

        if (inUse.Kind == AdapterKind.WiFi)
        {
            found.Add(state.SignalBars <= WeakBars
                ? new Finding(WifiId, CheckState.WorthALook, NetText.WifiTitle, NetText.Weak, HandOff: NetText.WeakHandOff)
                : new Finding(WifiId, CheckState.Fine, NetText.WifiTitle, NetText.Joined(state.SignalBars)));
        }

        if (inUse.Address is AddressKind.None or AddressKind.MadeUpByWindows)
        {
            found.Add(new Finding(AddressId, CheckState.Problem, NetText.AddressTitle, NetText.NoAddress,
                new FixOffer(FixKind.RenewAddress, inUse.Id, NetText.RenewFix, NetText.RenewWhatChanges, NeedsPermission: true)));
            return found;
        }

        if (state.Internet == InternetResult.Works)
        {
            found.Add(new Finding(AddressId, CheckState.Fine, NetText.AddressTitle, inUse.Address == AddressKind.SetByHand ? NetText.AddressByHand : NetText.AddressFine));
            if (state.ProxyOn)
            {
                found.Add(new Finding(ProxyId, CheckState.Fine, NetText.ProxyTitle, NetText.ProxyFine));
            }

            found.Add(new Finding(InternetId, CheckState.Fine, NetText.InternetTitle, NetText.InternetWorks));
            return found;
        }

        // A typed-in address is the likeliest cause when nothing past the PC works.
        found.Add(inUse.Address == AddressKind.SetByHand
            ? new Finding(AddressId, CheckState.WorthALook, NetText.AddressTitle, NetText.AddressByHand, HandOff: NetText.AddressByHandHandOff)
            : new Finding(AddressId, CheckState.Fine, NetText.AddressTitle, NetText.AddressFine));

        if (state.Internet == InternetResult.SignInPage)
        {
            found.Add(new Finding(InternetId, CheckState.WorthALook, NetText.InternetTitle, NetText.SignInPage, HandOff: NetText.SignInHandOff));
            return found;
        }

        switch (state.RouterAnswers)
        {
            case false:
                found.Add(new Finding(RouterId, CheckState.Problem, NetText.RouterTitle, NetText.RouterSilent, HandOff: NetText.RouterHandOff));
                return found;
            case null:
                found.Add(new Finding(RouterId, CheckState.CantTell, NetText.RouterTitle, NetText.RouterUnknown));
                break;
            default:
                found.Add(new Finding(RouterId, CheckState.Fine, NetText.RouterTitle, NetText.RouterAnswers));
                break;
        }

        if (state.NamesWork == false)
        {
            found.Add(new Finding(NamesId, CheckState.Problem, NetText.NamesTitle, NetText.NamesBroken,
                new FixOffer(FixKind.ForgetSavedAddresses, null, NetText.ForgetFix, NetText.ForgetWhatChanges)));
            return found;
        }

        if (state.ProxyOn)
        {
            found.Add(new Finding(ProxyId, CheckState.Problem, NetText.ProxyTitle, NetText.ProxyBroken,
                new FixOffer(FixKind.TurnOffProxy, null, NetText.ProxyFix, NetText.ProxyWhatChanges)));
            return found;
        }

        found.Add(state.Internet == InternetResult.NoAnswer
            ? new Finding(InternetId, CheckState.Problem, NetText.InternetTitle, NetText.NoInternet, HandOff: NetText.NoInternetHandOff)
            : new Finding(InternetId, CheckState.CantTell, NetText.InternetTitle, NetText.InternetUnknown));
        return found;
    }

    private static Finding Service(NetState state) => state.WifiService switch
    {
        ServiceState.Running => new Finding(ServiceId, CheckState.Fine, NetText.ServiceTitle, NetText.ServiceRunning),
        ServiceState.Stopped => new Finding(ServiceId, CheckState.Problem, NetText.ServiceTitle, NetText.ServiceStopped,
            new FixOffer(FixKind.RestartWifiService, null, NetText.ServiceFix, NetText.ServiceWhatChanges, NeedsPermission: true)),
        _ => new Finding(ServiceId, CheckState.CantTell, NetText.ServiceTitle, NetText.ServiceUnknown),
    };

    private static Finding NotConnected(NetState state, NetAdapter? wifi)
    {
        if (wifi is null)
        {
            return new Finding(CableId, CheckState.Problem, NetText.CableTitle, NetText.NoCable, HandOff: NetText.NoCableHandOff);
        }

        if (state.WifiRadio == RadioState.Off)
        {
            return new Finding(WifiId, CheckState.Problem, NetText.WifiTitle, NetText.WifiOff,
                new FixOffer(FixKind.TurnOnWifi, null, NetText.WifiOnFix, NetText.WifiOnWhatChanges), NetText.WifiOffHandOff);
        }

        // With the service stopped the service line already says why, so this isn't a second problem.
        return state.WifiService == ServiceState.Stopped
            ? new Finding(WifiId, CheckState.CantTell, NetText.WifiTitle, NetText.NotJoined)
            : new Finding(WifiId, CheckState.Problem, NetText.WifiTitle, NetText.NotJoined, HandOff: NetText.NotJoinedHandOff);
    }
}
