using System.Net.NetworkInformation;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Internet;
using AMFixIt.Core.Sound;

namespace AMFixIt.Tests.Internet;

public class NetCheckerTests
{
    private static readonly NetAdapter Wifi = new("{wifi}", @"PCI\WIFI", "Intel Wi-Fi 6", AdapterKind.WiFi);
    private static readonly NetAdapter Cable = new("{cable}", @"PCI\LAN", "Realtek GbE", AdapterKind.Cable);

    private static NetState Joined(InternetResult internet = InternetResult.NoAnswer) => new([Wifi with { Connected = true, Address = AddressKind.FromRouter, HasRouter = true }])
    {
        WifiRadio = RadioState.On,
        WifiService = ServiceState.Running,
        SignalBars = 4,
        RouterAnswers = true,
        NamesWork = true,
        Internet = internet,
    };

    [Fact]
    public void A_switched_off_wifi_adapter_is_switched_on_with_permission()
    {
        var finding = NetChecker.Check(new NetState([Wifi with { SwitchedOff = true }])).Single();

        Assert.Equal(FixKind.SwitchOnDevice, finding.Fix?.Kind);
        Assert.Equal(@"PCI\WIFI", finding.Fix?.Target);
        Assert.True(finding.Fix?.NeedsPermission);
        Assert.Contains("Intel Wi-Fi 6", finding.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Wifi_switched_off_on_purpose_does_not_matter_while_a_cable_works()
    {
        var found = NetChecker.Check(new NetState([Wifi with { SwitchedOff = true }, Cable with { Connected = true, Address = AddressKind.FromRouter, HasRouter = true }])
        {
            Internet = InternetResult.Works,
        });

        Assert.All(found, f => Assert.Equal(CheckState.Fine, f.State));
    }

    [Fact]
    public void Turning_wifi_on_needs_no_permission_and_can_be_undone()
    {
        var fix = NetChecker.Check(new NetState([Wifi]) { WifiRadio = RadioState.Off, WifiService = ServiceState.Running })
            .Single(f => f.Id == NetChecker.WifiId).Fix;

        Assert.Equal(FixKind.TurnOnWifi, fix?.Kind);
        Assert.False(fix?.NeedsPermission);
        Assert.Contains("undo", fix?.WhatChanges, StringComparison.Ordinal);
    }

    [Fact]
    public void A_cable_is_checked_before_wifi_when_both_are_connected()
    {
        var state = new NetState([Wifi with { Connected = true, Address = AddressKind.MadeUpByWindows }, Cable with { Connected = true, Address = AddressKind.FromRouter }])
        {
            Internet = InternetResult.Works,
        };

        Assert.Equal(Cable.Id, state.InUse?.Id);
        Assert.DoesNotContain(NetChecker.Check(state), f => f.Id == NetChecker.AddressId && f.State == CheckState.Problem);
    }

    [Fact]
    public void A_connection_with_a_router_is_checked_before_one_without()
    {
        var state = new NetState([Cable with { Connected = true, Address = AddressKind.MadeUpByWindows }, Wifi with { Connected = true, Address = AddressKind.FromRouter, HasRouter = true }]);

        Assert.Equal(Wifi.Id, state.InUse?.Id);
    }

    [Fact]
    public void It_stops_at_the_first_broken_link()
    {
        var found = NetChecker.Check(Joined() with { RouterAnswers = false, NamesWork = false, ProxyOn = true });

        Assert.Equal(NetChecker.RouterId, found[^1].Id);
        Assert.Single(found, f => f.State == CheckState.Problem);
    }

    [Fact]
    public void Asking_for_an_address_names_the_connection_and_needs_permission()
    {
        var fix = NetChecker.Check(Joined() with { Adapters = [Wifi with { Connected = true, Address = AddressKind.MadeUpByWindows }] })[^1].Fix;

        Assert.Equal(FixKind.RenewAddress, fix?.Kind);
        Assert.Equal("{wifi}", fix?.Target);
        Assert.True(fix?.NeedsPermission);
    }

    [Fact]
    public void A_working_proxy_is_fine_and_a_broken_one_can_be_turned_off()
    {
        Assert.Contains(NetChecker.Check(Joined(InternetResult.Works) with { ProxyOn = true }), f => f.Id == NetChecker.ProxyId && f.State == CheckState.Fine);

        var broken = NetChecker.Check(Joined() with { ProxyOn = true })[^1];
        Assert.Equal(FixKind.TurnOffProxy, broken.Fix?.Kind);
        Assert.False(broken.Fix?.NeedsPermission);
    }

    [Fact]
    public void A_router_that_could_not_be_tried_is_never_shown_as_fine()
    {
        var found = NetChecker.Check(Joined() with { RouterAnswers = null });

        Assert.Equal(CheckState.CantTell, found.Single(f => f.Id == NetChecker.RouterId).State);
    }

    [Fact]
    public void A_sign_in_page_is_worth_a_look_with_what_to_do()
    {
        var finding = NetChecker.Check(Joined(InternetResult.SignInPage))[^1];

        Assert.Equal(CheckState.WorthALook, finding.State);
        Assert.Contains(NetText.OpenSignIn, finding.HandOff, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Intel(R) Wi-Fi 6 AX201 160MHz", NetworkInterfaceType.Wireless80211, AdapterKind.WiFi)]
    [InlineData("Realtek PCIe GbE Family Controller", NetworkInterfaceType.Ethernet, AdapterKind.Cable)]
    [InlineData("Bluetooth Device (Personal Area Network)", NetworkInterfaceType.Ethernet, AdapterKind.Other)]
    [InlineData("TAP-Windows Adapter V9", NetworkInterfaceType.Ethernet, AdapterKind.Other)]
    [InlineData("Killer(R) Wireless-AC 1550", null, AdapterKind.WiFi)]
    [InlineData("Intel(R) Ethernet Connection I219-V", null, AdapterKind.Cable)]
    [InlineData("Some phone", NetworkInterfaceType.Ppp, AdapterKind.Other)]
    [InlineData("Microsoft Hyper-V Network Adapter", NetworkInterfaceType.Ethernet, AdapterKind.Cable)]
    [InlineData("Hyper-V Virtual Ethernet Adapter", NetworkInterfaceType.Ethernet, AdapterKind.Other)]
    [InlineData("Mellanox ConnectX-5 Ex Virtual Adapter", NetworkInterfaceType.Ethernet, AdapterKind.Other)]
    public void Adapters_are_told_apart(string name, NetworkInterfaceType? type, AdapterKind expected)
    {
        Assert.Equal(expected, NetKinds.KindOf(name, type));
    }
}
