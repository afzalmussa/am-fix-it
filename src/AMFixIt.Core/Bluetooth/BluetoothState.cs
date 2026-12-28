using AMFixIt.Core.Internet;
using AMFixIt.Core.Sound;

namespace AMFixIt.Core.Bluetooth;

/// <summary>The PC's own Bluetooth part, as Device Manager lists it.</summary>
public sealed record BluetoothAdapter(string InstanceId, string Name, int ProblemCode);

/// <summary>Something paired with the PC, such as headphones or a mouse.</summary>
public sealed record PairedDevice(string Name, bool Connected);

public sealed record BluetoothState(IReadOnlyList<BluetoothAdapter> Adapters, IReadOnlyList<PairedDevice> Paired)
{
    public bool AdaptersUnknown { get; init; }

    public RadioState Radio { get; init; } = RadioState.Unknown;

    public ServiceState Service { get; init; } = ServiceState.Unknown;
}

public interface IBluetoothSystem
{
    Task<BluetoothState> ReadAsync(CancellationToken stop = default);

    Task<bool> SetRadioAsync(bool on);
}
