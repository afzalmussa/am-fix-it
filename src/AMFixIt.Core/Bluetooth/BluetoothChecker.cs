using AMFixIt.Core.Fixing;
using AMFixIt.Core.Internet;
using AMFixIt.Core.Sound;

namespace AMFixIt.Core.Bluetooth;

/// <summary>Decides why a Bluetooth device won't connect: the PC's Bluetooth, whether it's on, the service, then the devices.</summary>
public static class BluetoothChecker
{
    public const string AdapterId = "bt.adapter";
    public const string RadioId = "bt.radio";
    public const string ServiceId = "bt.service";
    public const string DevicesId = "bt.devices";

    public static IReadOnlyList<Finding> Check(BluetoothState state)
    {
        var found = new List<Finding> { Adapter(state, out var working) };
        if (!working)
        {
            return found;
        }

        if (state.Service == ServiceState.Stopped)
        {
            found.Add(new Finding(ServiceId, CheckState.Problem, BluetoothText.ServiceTitle, BluetoothText.ServiceStopped,
                new FixOffer(FixKind.RestartBluetoothService, null, BluetoothText.ServiceFix, BluetoothText.ServiceWhatChanges, NeedsPermission: true)));
            return found;
        }

        found.Add(new Finding(ServiceId, state.Service == ServiceState.Running ? CheckState.Fine : CheckState.CantTell, BluetoothText.ServiceTitle,
            state.Service == ServiceState.Running ? BluetoothText.ServiceRunning : BluetoothText.ServiceUnknown));

        switch (state.Radio)
        {
            case RadioState.Off:
                found.Add(new Finding(RadioId, CheckState.Problem, BluetoothText.RadioTitle, BluetoothText.RadioOff,
                    new FixOffer(FixKind.TurnOnBluetooth, null, BluetoothText.RadioOnFix, BluetoothText.RadioOnWhatChanges)));
                return found;
            case RadioState.On:
                found.Add(new Finding(RadioId, CheckState.Fine, BluetoothText.RadioTitle, BluetoothText.RadioOn));
                break;
            default:
                found.Add(new Finding(RadioId, CheckState.CantTell, BluetoothText.RadioTitle, BluetoothText.RadioUnknown));
                break;
        }

        // Not connected can be on purpose, such as headphones in their case, so it's worth a look rather than a problem.
        var connected = state.Paired.Where(d => d.Connected).Select(d => d.Name).ToList();
        found.Add(state.Paired.Count == 0
            ? new Finding(DevicesId, CheckState.WorthALook, BluetoothText.DevicesTitle, BluetoothText.NothingPaired, HandOff: BluetoothText.PairHandOff)
            : connected.Count == 0
                ? new Finding(DevicesId, CheckState.WorthALook, BluetoothText.DevicesTitle, BluetoothText.NoneConnected(state.Paired.Count), HandOff: BluetoothText.ReconnectHandOff)
                : new Finding(DevicesId, CheckState.Fine, BluetoothText.DevicesTitle, BluetoothText.Connected(connected), HandOff: BluetoothText.ReconnectHandOff));
        return found;
    }

    private static Finding Adapter(BluetoothState state, out bool working)
    {
        working = false;
        if (state.AdaptersUnknown)
        {
            return new Finding(AdapterId, CheckState.CantTell, BluetoothText.AdapterTitle, BluetoothText.AdapterUnknown);
        }

        if (state.Adapters.FirstOrDefault(a => a.ProblemCode == 0) is { } fine)
        {
            working = true;
            return new Finding(AdapterId, CheckState.Fine, BluetoothText.AdapterTitle, BluetoothText.Found(fine.Name));
        }

        if (state.Adapters.FirstOrDefault(a => a.ProblemCode == 22) is { } off)
        {
            return new Finding(AdapterId, CheckState.Problem, BluetoothText.AdapterTitle, BluetoothText.SwitchedOff(off.Name),
                new FixOffer(FixKind.SwitchOnDevice, off.InstanceId, BluetoothText.SwitchOnFix, BluetoothText.SwitchOnWhatChanges(off.Name), NeedsPermission: true));
        }

        return state.Adapters.FirstOrDefault() is { } broken
            ? new Finding(AdapterId, CheckState.Problem, BluetoothText.AdapterTitle, BluetoothText.DriverProblem(broken.Name), HandOff: BluetoothText.DriverHandOff)
            : new Finding(AdapterId, CheckState.Problem, BluetoothText.AdapterTitle, BluetoothText.NoAdapter, HandOff: BluetoothText.NoAdapterHandOff);
    }
}
