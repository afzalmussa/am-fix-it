namespace AMFixIt.Core.Fixing;

/// <summary>Whether Pro is switched on. Behind an interface so screens can be tested both ways.</summary>
public interface IProGate
{
    bool IsPro { get; }
}

/// <summary>A gate that's always open, for test mode screens and tests that aren't about Pro.</summary>
public sealed class AlwaysPro : IProGate
{
    public bool IsPro => true;
}

/// <summary>
/// Which fixes are Pro. The line is administrator rights: Free does the fixes a person could click themselves in
/// Settings, and Pro does the ones that need Windows' permission. Un-pausing a printer needs permission too, but stays
/// Free because the plan agreed it with the simple fixes. Free still says how to do each Pro fix by hand.
/// </summary>
public static class ProFixes
{
    public const string ButtonText = "Fix it with Pro";

    public static bool IsPro(FixKind kind) => kind is FixKind.SwitchOnDevice or FixKind.RestartSoundService
        or FixKind.UsePrinterOnline or FixKind.ClearPrintQueue or FixKind.RestartPrintService
        or FixKind.RestartWifiService or FixKind.RenewAddress or FixKind.ForgetSavedAddresses
        or FixKind.AllowCameraForPc or FixKind.AllowMicrophoneForPc or FixKind.RestartBluetoothService;

    private const string Services = "To do it yourself, type Services in the Start menu and open it, then right-click";

    private const string PrintQueue = "To do it yourself, open Settings > Bluetooth & devices > Printers & scanners, choose the printer and click Open print queue.";

    /// <summary>Fixes on the screens that are Pro as a whole, Bluetooth and microphone.</summary>
    public static bool IsOnProScreen(FixKind kind) => kind is FixKind.ChooseInput or FixKind.TurnUpInput or FixKind.SwitchOnInput
        or FixKind.AllowMicrophoneForPc or FixKind.AllowMicrophoneForApps or FixKind.AllowMicrophoneForDesktopApps or FixKind.AllowMicrophoneForApp
        or FixKind.TurnOnBluetooth or FixKind.RestartBluetoothService;

    /// <summary>How to do a Pro fix by hand, shown in the free version.</summary>
    public static string Steps(FixKind kind) => kind switch
    {
        FixKind.SwitchOnDevice => "To do it yourself, right-click the Start button, choose Device Manager, find it in the list, right-click it and choose Enable device.",
        FixKind.RestartSoundService => $"{Services} Windows Audio and choose Restart.",
        FixKind.RestartPrintService => $"{Services} Print Spooler and choose Restart.",
        FixKind.RestartWifiService => $"{Services} WLAN AutoConfig and choose Restart.",
        FixKind.UsePrinterOnline => $"{PrintQueue} Then open the Printer menu and untick Use printer offline.",
        FixKind.ClearPrintQueue => $"{PrintQueue} Then open the Printer menu and choose Cancel all documents. If one won't go, restart the PC.",
        FixKind.RenewAddress => "To do it yourself, switch Wi-Fi off and on again in the taskbar, or unplug the network cable for ten seconds. Restarting the PC does the same.",
        FixKind.ForgetSavedAddresses => "To do it yourself, restart the PC, which also makes Windows look them up afresh.",
        FixKind.AllowCameraForPc => "To do it yourself, open Settings > Privacy & security > Camera and switch on Camera access.",
        FixKind.AllowMicrophoneForPc => "To do it yourself, open Settings > Privacy & security > Microphone and switch on Microphone access.",
        FixKind.RestartBluetoothService => $"{Services} Bluetooth Support Service and choose Restart.",

        // The whole Bluetooth and microphone screens are Pro, so their simple fixes have steps too.
        FixKind.ChooseInput => "To do it yourself, open Settings > System > Sound and choose it under Input.",
        FixKind.TurnUpInput => "To do it yourself, open Settings > System > Sound, choose the microphone under Input and turn up its volume.",
        FixKind.SwitchOnInput => "To do it yourself, open Settings > System > Sound > All sound devices, choose the microphone and click Allow.",
        FixKind.AllowMicrophoneForApps => "To do it yourself, open Settings > Privacy & security > Microphone and switch on Let apps access your microphone.",
        FixKind.AllowMicrophoneForDesktopApps => "To do it yourself, open Settings > Privacy & security > Microphone and switch on Let desktop apps access your microphone.",
        FixKind.AllowMicrophoneForApp => "To do it yourself, open Settings > Privacy & security > Microphone and switch it on in the list of apps.",
        FixKind.TurnOnBluetooth => "To do it yourself, click Bluetooth in the taskbar's quick settings, or switch it on in Settings > Bluetooth & devices.",
        _ => "",
    };
}
