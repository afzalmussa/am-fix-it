using AMFixIt.Core.Bluetooth;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Platform;

namespace AMFixIt.ViewModels;

/// <summary>The extra button on the "Bluetooth won't connect" screen. Pairing is done in Settings.</summary>
public static class BluetoothActions
{
    public static IReadOnlyList<ProblemAction> Make(IShell shell) =>
    [
        new(BluetoothText.BluetoothSettings, () =>
        {
            shell.OpenSettings(BluetoothText.BluetoothSettingsAddress);
            return Task.FromResult<string?>(null);
        }),
    ];
}
