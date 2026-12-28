namespace AMFixIt.Core.Fixing;

/// <summary>
/// One fix that needs administrator rights. The part of the app that has them only accepts these, and checks the
/// target again itself before doing anything.
/// </summary>
public sealed record PermissionRequest(FixKind Kind, string? Target);

/// <summary>Does fixes that need administrator rights. Windows asks the person for permission each time.</summary>
public interface IPermissionHelper
{
    Task<FixOutcome> RunAsync(PermissionRequest request, CancellationToken stop = default);
}

/// <summary>The fixes that can be done with permission. Anything else is refused, whoever asks.</summary>
public static class PermissionRules
{
    public static bool IsAllowed(FixKind kind) => kind is FixKind.SwitchOnDevice or FixKind.RestartSoundService
        or FixKind.ResumePrinter or FixKind.UsePrinterOnline or FixKind.ClearPrintQueue or FixKind.RestartPrintService
        or FixKind.RestartWifiService or FixKind.RenewAddress or FixKind.AllowCameraForPc or FixKind.AllowMicrophoneForPc or FixKind.RestartBluetoothService;
}
