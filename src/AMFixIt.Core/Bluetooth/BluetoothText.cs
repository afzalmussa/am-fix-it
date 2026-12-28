namespace AMFixIt.Core.Bluetooth;

/// <summary>Everything the Bluetooth checks say. Kept together so the wording tests read all of it.</summary>
public static class BluetoothText
{
    public const string Heading = "Bluetooth won't connect";

    public const string Checking = "Checking Bluetooth.";

    public const string CouldntRead = "Windows didn't answer when asked about Bluetooth, so nothing could be checked. Click Check again in a moment.";

    public const string TryIt = "Try your Bluetooth device to make sure.";

    public const string AdapterTitle = "Bluetooth on this PC";

    public const string AdapterUnknown = "Device Manager didn't answer, so Bluetooth couldn't be checked.";

    public const string NoAdapter = "Windows can't find any Bluetooth on this PC.";

    public const string NoAdapterHandOff =
        "Many desktop PCs have no Bluetooth: a small USB Bluetooth adapter adds it. On a laptop, the driver may be missing: AM Update can look for one, or use the support page of the company that made your PC.";

    public static string Found(string name) => $"Windows has found {name}.";

    public static string SwitchedOff(string name) => $"{name} is switched off in Device Manager, so Bluetooth can't work.";

    public const string SwitchOnFix = "Switch it on";

    public static string SwitchOnWhatChanges(string name) => $"AM Fix It will switch {name} back on. Windows will ask for permission first.";

    public static string DriverProblem(string name) => $"{name} is there, but Windows says its driver isn't working.";

    public const string DriverHandOff = "Restart the PC first. If that doesn't help, AM Update can look for a newer Bluetooth driver.";

    public const string RadioTitle = "Bluetooth";

    public const string RadioOn = "Bluetooth is on.";

    public const string RadioOff = "Bluetooth is switched off, so nothing can connect.";

    public const string RadioOnFix = "Switch Bluetooth on";

    public const string RadioOnWhatChanges = "AM Fix It will switch Bluetooth on, the same as the Bluetooth button in the taskbar. You can undo this afterwards.";

    public const string RadioUnknown = "Windows didn't say whether Bluetooth is on.";

    public const string ServiceTitle = "Windows' Bluetooth service";

    public const string ServiceRunning = "It's running.";

    public const string ServiceUnknown = "Windows didn't say whether its Bluetooth service is running.";

    public const string ServiceStopped = "It has stopped, so Bluetooth devices can't connect.";

    public const string ServiceFix = "Restart it";

    public const string ServiceWhatChanges = "AM Fix It will restart Windows' Bluetooth service. Windows will ask for permission first.";

    public const string DevicesTitle = "Paired devices";

    public const string NothingPaired = "Nothing has been paired with this PC yet.";

    public const string PairHandOff =
        "Put the device into pairing mode: usually hold its power or Bluetooth button until a light flashes. Then open Bluetooth settings, click Add device and choose Bluetooth.";

    public static string Connected(IReadOnlyList<string> names) => names.Count == 1
        ? $"{names[0]} is connected."
        : $"{string.Join(", ", names.SkipLast(1))} and {names[^1]} are connected.";

    public static string NoneConnected(int paired) => paired == 1
        ? "1 device is paired, but it isn't connected now."
        : $"{paired} devices are paired, but none is connected now.";

    public const string ReconnectHandOff =
        "Switch the device off and on, and make sure it's charged and close to the PC. If it still won't connect, open Bluetooth settings, remove it, and pair it again. " +
        "Headphones can only connect to one thing at a time, so disconnect them from your phone first.";

    public const string BluetoothSettings = "Open Bluetooth settings";

    public const string BluetoothSettingsAddress = "ms-settings:bluetooth";

    public const string TurnedOn = "Bluetooth was switched on.";
}
