using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Sound;

namespace AMFixIt.Windows.Sound;

/// <summary>Reads and changes Windows' sound settings for the signed-in person, through Windows' own interfaces.</summary>
public sealed class WindowsSoundSystem(IAppLog log) : ISoundSystem
{
    public const string SoundService = "Audiosrv";
    public const string EndpointService = "AudioEndpointBuilder";

    private static Guid _noContext = Guid.Empty;

    public Task<SoundState> ReadAsync(CancellationToken stop = default) => Task.Run(Read, stop);

    private SoundState Read()
    {
        var outputs = Safely("the sound outputs", ReadOutputs);
        var cards = Safely("Device Manager's sound devices", ReadCards);
        var apps = outputs?.FirstOrDefault(o => o.IsDefault && o.State == OutputState.Active) is { } current
            ? Safely("the programs' volumes", () => ReadApps(current.Id)) ?? []
            : [];
        var state = new SoundState(outputs ?? [], cards ?? [], apps, ReadService()) { OutputsUnknown = outputs is null, CardsUnknown = cards is null };
        outputs ??= [];
        log.Info($"Sound: {outputs.Count} outputs ({string.Join(", ", outputs.Select(o => $"{o.Kind} {o.State}{(o.IsDefault ? " default" : "")}"))}), " +
                 $"{state.Cards.Count} devices, {apps.Count} programs, service {state.Service}.");
        return state;
    }

    private List<SoundOutput> ReadOutputs() => ReadEndpoints(DataFlow.Render);

    /// <summary>The microphones, read the same way as outputs. Their ids work with the same change functions.</summary>
    public IReadOnlyList<SoundOutput>? ReadInputs() => Safely("the microphones", () => ReadEndpoints(DataFlow.Capture));

    public ServiceState ServiceState => ReadService();

    private List<SoundOutput> ReadEndpoints(DataFlow flow)
    {
        var enumerator = Enumerator();
        string? defaultId = null;
        if (enumerator.GetDefaultAudioEndpoint(flow, Role.Communications, out var communications) == 0 && flow == DataFlow.Capture)
        {
            communications.GetId(out defaultId);
        }

        if (defaultId is null && enumerator.GetDefaultAudioEndpoint(flow, Role.Multimedia, out var current) == 0)
        {
            current.GetId(out defaultId);
        }

        Check(enumerator.EnumAudioEndpoints(flow, DeviceState.All, out var devices));
        Check(devices.GetCount(out var count));
        var outputs = new List<SoundOutput>();
        for (uint i = 0; i < count; i++)
        {
            if (devices.Item(i, out var device) != 0 || device.GetId(out var id) != 0 || device.GetState(out var state) != 0)
            {
                continue;
            }

            var name = flow == DataFlow.Capture ? "Microphone" : "Sound output";
            var kind = OutputKind.Other;
            if (device.OpenPropertyStore(0, out var properties) == 0)
            {
                name = Text(properties, CoreAudio.FriendlyName) ?? name;
                kind = KindOf(Number(properties, CoreAudio.FormFactor), Text(properties, CoreAudio.EnumeratorName));
            }

            var output = new SoundOutput(id, name, kind, StateOf(state), id == defaultId);
            if (output.State == OutputState.Active && Volume(device) is { } volume)
            {
                Check(volume.GetMasterVolumeLevelScalar(out var level));
                Check(volume.GetMute(out var muted));
                output = output with { Volume = Math.Round(level, 3), Muted = muted };
            }

            outputs.Add(output);
        }

        return outputs;
    }

    private static OutputState StateOf(DeviceState state) => state switch
    {
        DeviceState.Active => OutputState.Active,
        DeviceState.Disabled => OutputState.SwitchedOff,
        DeviceState.Unplugged => OutputState.Unplugged,
        _ => OutputState.Missing,
    };

    /// <summary>From Windows' form factor numbers in mmdeviceapi.h, and whether it's connected by Bluetooth.</summary>
    private static OutputKind KindOf(uint? formFactor, string? enumerator) =>
        enumerator is not null && enumerator.StartsWith("BTH", StringComparison.OrdinalIgnoreCase)
            ? OutputKind.Bluetooth
            : formFactor switch
            {
                1 => OutputKind.Speakers,
                3 => OutputKind.Headphones,
                5 => OutputKind.Headset,
                8 => OutputKind.Digital,
                9 => OutputKind.Screen,
                _ => OutputKind.Other,
            };

    private List<AppSound> ReadApps(string output)
    {
        var apps = new List<AppSound>();
        foreach (var (session, volume) in Sessions(output))
        {
            if (session.GetState(out var state) != 0 || state == SessionState.Expired ||
                session.GetSessionInstanceIdentifier(out var id) != 0 ||
                volume.GetMasterVolume(out var level) != 0 || volume.GetMute(out var muted) != 0)
            {
                continue;
            }

            apps.Add(new AppSound(id, NameOf(session), Math.Round(level, 3), muted));
        }

        return apps;
    }

    private static string NameOf(IAudioSessionControl2 session)
    {
        if (session.IsSystemSoundsSession() == 0)
        {
            return "System sounds";
        }

        if (session.GetProcessId(out var processId) == 0)
        {
            try
            {
                using var process = Process.GetProcessById((int)processId);
                try
                {
                    if (process.MainModule?.FileVersionInfo.FileDescription is { Length: > 0 } description)
                    {
                        return description;
                    }
                }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
                {
                    // A program running as administrator can't be looked into. Its name is enough.
                }

                return process.ProcessName;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                // It closed.
            }
        }

        return session.GetDisplayName(out var name) == 0 && name.Length > 0 ? name : "A program";
    }

    private List<SoundCard> ReadCards()
    {
        using var search = new ManagementObjectSearcher("SELECT PNPDeviceID, Name, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE PNPClass = 'MEDIA'");
        var cards = new List<SoundCard>();
        foreach (var device in search.Get().Cast<ManagementObject>())
        {
            using (device)
            {
                if (device["PNPDeviceID"] is string id)
                {
                    cards.Add(new SoundCard(id, device["Name"] as string ?? "Sound device", Convert.ToInt32(device["ConfigManagerErrorCode"] ?? 0)));
                }
            }
        }

        return cards;
    }

    private ServiceState ReadService()
    {
        try
        {
            using var service = new ServiceController(SoundService);
            return service.Status == ServiceControllerStatus.Running ? ServiceState.Running : ServiceState.Stopped;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            log.Warning("Couldn't read whether the sound service is running.", ex);
            return ServiceState.Unknown;
        }
    }

    public bool ChooseOutput(string output) => Try("choose the output", () =>
    {
        var policy = (IPolicyConfig)new PolicyConfigObject();
        foreach (var role in new[] { Role.Console, Role.Multimedia, Role.Communications })
        {
            Check(policy.SetDefaultEndpoint(output, role));
        }
    });

    public bool SetOutputVolume(string output, double? volume, bool? muted) => Try("change the volume", () =>
    {
        Check(Enumerator().GetDevice(output, out var device));
        var control = Volume(device) ?? throw new COMException("No volume control.");
        if (volume is { } level)
        {
            Check(control.SetMasterVolumeLevelScalar((float)Math.Clamp(level, 0, 1), ref _noContext));
        }

        if (muted is { } mute)
        {
            Check(control.SetMute(mute, ref _noContext));
        }
    });

    public bool SetAppVolume(string output, string session, double? volume, bool? muted) => Try("change the program's volume", () =>
    {
        foreach (var (control, simple) in Sessions(output))
        {
            if (control.GetSessionInstanceIdentifier(out var id) != 0 || id != session)
            {
                continue;
            }

            if (volume is { } level)
            {
                Check(simple.SetMasterVolume((float)Math.Clamp(level, 0, 1), ref _noContext));
            }

            if (muted is { } mute)
            {
                Check(simple.SetMute(mute, ref _noContext));
            }

            return;
        }

        throw new COMException("The program's sound has gone.");
    });

    public bool SwitchOutput(string output, bool on) => Try(on ? "switch the output on" : "switch the output off", () =>
        Check(((IPolicyConfig)new PolicyConfigObject()).SetEndpointVisibility(output, on)));

    private static IMMDeviceEnumerator Enumerator() => (IMMDeviceEnumerator)new MMDeviceEnumeratorObject();

    private static IAudioEndpointVolume? Volume(IMMDevice device)
    {
        var id = CoreAudio.EndpointVolumeId;
        return device.Activate(ref id, CoreAudio.AllContexts, IntPtr.Zero, out var volume) == 0 ? volume as IAudioEndpointVolume : null;
    }

    private static IEnumerable<(IAudioSessionControl2 Control, ISimpleAudioVolume Volume)> Sessions(string output)
    {
        Check(Enumerator().GetDevice(output, out var device));
        var id = CoreAudio.SessionManagerId;
        Check(device.Activate(ref id, CoreAudio.AllContexts, IntPtr.Zero, out var manager));
        Check(((IAudioSessionManager2)manager).GetSessionEnumerator(out var sessions));
        Check(sessions.GetCount(out var count));
        for (var i = 0; i < count; i++)
        {
            if (sessions.GetSession(i, out var session) == 0 && session is ISimpleAudioVolume volume)
            {
                yield return (session, volume);
            }
        }
    }

    private static string? Text(IPropertyStore properties, PropertyKey key)
    {
        if (properties.GetValue(ref key, out var value) != 0)
        {
            return null;
        }

        try
        {
            return value.Type == PropVariant.Text ? Marshal.PtrToStringUni(value.Pointer) : null;
        }
        finally
        {
            CoreAudio.PropVariantClear(ref value);
        }
    }

    private static uint? Number(IPropertyStore properties, PropertyKey key)
    {
        if (properties.GetValue(ref key, out var value) != 0)
        {
            return null;
        }

        try
        {
            return value.Type == PropVariant.Number ? value.Value : null;
        }
        finally
        {
            CoreAudio.PropVariantClear(ref value);
        }
    }

    private static void Check(int result)
    {
        if (result != 0)
        {
            Marshal.ThrowExceptionForHR(result);
        }
    }

    private T? Safely<T>(string what, Func<T> read) where T : class
    {
        try
        {
            return read();
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or ManagementException or UnauthorizedAccessException)
        {
            log.Warning($"Couldn't read {what}.", ex);
            return null;
        }
    }

    private bool Try(string what, Action change)
    {
        try
        {
            change();
            return true;
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or UnauthorizedAccessException)
        {
            log.Warning($"Windows wouldn't {what}.", ex);
            return false;
        }
    }
}
