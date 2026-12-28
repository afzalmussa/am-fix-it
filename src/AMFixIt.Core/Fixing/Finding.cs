namespace AMFixIt.Core.Fixing;

/// <summary>How one check came out.</summary>
public enum CheckState
{
    /// <summary>Nothing wrong here.</summary>
    Fine,

    /// <summary>Found a cause. Usually there's a fix to go with it.</summary>
    Problem,

    /// <summary>
    /// Worth a look, but it might be how the person wants it, such as sound going to a TV on purpose. Never counts as
    /// a problem on its own.
    /// </summary>
    WorthALook,

    /// <summary>Windows didn't answer, so the app can't say either way. Never shown as fine.</summary>
    CantTell,
}

/// <summary>What one check found, in the person's words.</summary>
/// <param name="Id">The same check always has the same id, so after a fix the app can find it again and see whether it passed.</param>
/// <param name="HandOff">What to try next when the app can't fix it itself.</param>
public sealed record Finding(string Id, CheckState State, string Title, string Detail, FixOffer? Fix = null, string? HandOff = null)
{
    public bool NeedsAttention => State is CheckState.Problem or CheckState.WorthALook;
}

/// <summary>Every kind of change the app knows how to make. Nothing outside this list can ever be done.</summary>
public enum FixKind
{
    /// <summary>Send sound to a different output. Can be undone.</summary>
    ChooseOutput,

    /// <summary>Unmute an output and, if it's almost silent, turn it up. Can be undone.</summary>
    TurnUpOutput,

    /// <summary>Unmute one program and, if it's almost silent, turn it up. Can be undone.</summary>
    TurnUpApp,

    /// <summary>Switch back on an output that was switched off in Windows' sound settings. Can be undone.</summary>
    SwitchOnOutput,

    /// <summary>Switch back on a sound card, network adapter or camera that was switched off in Device Manager. Needs permission.</summary>
    SwitchOnDevice,

    /// <summary>Restart Windows' two sound services. Needs permission.</summary>
    RestartSoundService,

    /// <summary>Make a printer the one documents go to. Can be undone.</summary>
    ChoosePrinter,

    /// <summary>Carry on printing on a printer that was paused. Needs permission.</summary>
    ResumePrinter,

    /// <summary>Turn off "Use printer offline". Needs permission.</summary>
    UsePrinterOnline,

    /// <summary>Delete every document waiting to print and restart the print service. Needs permission.</summary>
    ClearPrintQueue,

    /// <summary>Restart Windows' print service. Needs permission.</summary>
    RestartPrintService,

    /// <summary>Switch the PC's Wi-Fi on. Can be undone.</summary>
    TurnOnWifi,

    /// <summary>Restart Windows' Wi-Fi service (WLAN AutoConfig). Needs permission.</summary>
    RestartWifiService,

    /// <summary>Ask the router for a new network address. Needs permission.</summary>
    RenewAddress,

    /// <summary>Forget the website addresses Windows has remembered, so it looks them up again.</summary>
    ForgetSavedAddresses,

    /// <summary>Stop sending web traffic through a proxy server. Can be undone.</summary>
    TurnOffProxy,

    /// <summary>Turn on "Camera access" for the whole PC. Needs permission.</summary>
    AllowCameraForPc,

    /// <summary>Turn on "Let apps access your camera". Can be undone.</summary>
    AllowCameraForApps,

    /// <summary>Turn on "Let desktop apps access your camera", which covers most video call programs and browsers. Can be undone.</summary>
    AllowCameraForDesktopApps,

    /// <summary>Let one app from the Microsoft Store use the camera. Can be undone.</summary>
    AllowCameraForApp,

    /// <summary>Make a microphone the one calls and recordings use. Can be undone.</summary>
    ChooseInput,

    /// <summary>Unmute a microphone and, if it's almost silent, turn it up. Can be undone.</summary>
    TurnUpInput,

    /// <summary>Switch back on a microphone that was switched off in Windows' sound settings. Can be undone.</summary>
    SwitchOnInput,

    /// <summary>Turn on "Microphone access" for the whole PC. Needs permission.</summary>
    AllowMicrophoneForPc,

    /// <summary>Turn on "Let apps access your microphone". Can be undone.</summary>
    AllowMicrophoneForApps,

    /// <summary>Turn on "Let desktop apps access your microphone". Can be undone.</summary>
    AllowMicrophoneForDesktopApps,

    /// <summary>Let one app from the Microsoft Store use the microphone. Can be undone.</summary>
    AllowMicrophoneForApp,

    /// <summary>Switch Bluetooth on. Can be undone.</summary>
    TurnOnBluetooth,

    /// <summary>Restart Windows' Bluetooth service. Needs permission.</summary>
    RestartBluetoothService,
}

/// <summary>A fix the app can make, and exactly what it will change.</summary>
/// <param name="Target">Which output, program or device. Never a command or a file.</param>
/// <param name="WhatChanges">Shown in the question before anything changes.</param>
/// <param name="NeedsPermission">Windows will ask the person for permission, because it needs administrator rights.</param>
public sealed record FixOffer(FixKind Kind, string? Target, string ButtonText, string WhatChanges, bool NeedsPermission = false)
{
    /// <summary>For a program's sound: which output it plays on.</summary>
    public string? Output { get; init; }
}
