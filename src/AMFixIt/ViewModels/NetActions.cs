using AMFixIt.Core.Fixing;
using AMFixIt.Core.Internet;
using AMFixIt.Core.Platform;

namespace AMFixIt.ViewModels;

/// <summary>The extra buttons on the "No Wi-Fi or internet" screen.</summary>
public static class NetActions
{
    public static IReadOnlyList<ProblemAction> Make(IShell shell) =>
    [
        new(NetText.ShowNetworks, () =>
        {
            shell.OpenSettings(NetText.ShowNetworksAddress);
            return Task.FromResult<string?>(null);
        }),
        new(NetText.OpenSignIn, () =>
        {
            shell.OpenSignInPage();
            return Task.FromResult<string?>(null);
        }),
        new(NetText.NetworkSettings, () =>
        {
            shell.OpenSettings(NetText.NetworkSettingsAddress);
            return Task.FromResult<string?>(null);
        }, IsLink: true),
    ];
}
