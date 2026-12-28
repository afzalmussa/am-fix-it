using AMFixIt.Core.Logging;
using AMFixIt.Core.Microphone;
using AMFixIt.Core.Privacy;
using AMFixIt.Windows.Sound;

namespace AMFixIt.Windows.Microphone;

/// <summary>Reads the microphones through Windows' sound functions and the microphone privacy page.</summary>
public sealed class WindowsMicSystem(WindowsSoundSystem sound, IPrivacySwitches privacy, IAppLog log) : IMicSystem
{
    public Task<MicState> ReadAsync(CancellationToken stop = default) => Task.Run(() =>
    {
        var inputs = sound.ReadInputs();
        var state = new MicState(inputs ?? [], sound.ServiceState, privacy.Read()) { InputsUnknown = inputs is null };
        log.Info($"Microphone: {state.Inputs.Count} inputs ({string.Join(", ", state.Inputs.Select(i => $"{i.Kind} {i.State}{(i.IsDefault ? " default" : "")}"))}), " +
                 $"rule {state.Privacy.BlockedByRule}, PC {state.Privacy.ForPc}, apps {state.Privacy.ForApps}, programs {state.Privacy.ForDesktopApps}, " +
                 $"{state.Privacy.DeniedApps.Count} apps switched off.");
        return state;
    }, stop);
}
