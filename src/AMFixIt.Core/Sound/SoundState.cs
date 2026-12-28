using System.Text.Json.Serialization;

namespace AMFixIt.Core.Sound;

/// <summary>What kind of thing sound comes out of. Decides which output is the likeliest one the person wants.</summary>
public enum OutputKind
{
    Speakers,
    Headphones,
    Headset,

    /// <summary>A monitor or TV, through HDMI or DisplayPort. Many monitors have no speakers.</summary>
    Screen,

    /// <summary>A digital socket for an amplifier or sound bar.</summary>
    Digital,

    Bluetooth,
    Other,
}

public enum OutputState
{
    Active,

    /// <summary>Switched off in Windows' sound settings.</summary>
    SwitchedOff,

    /// <summary>The socket is there but nothing is plugged into it.</summary>
    Unplugged,

    /// <summary>Windows remembers it, but the device isn't there now.</summary>
    Missing,
}

public enum ServiceState
{
    Running,
    Stopped,

    /// <summary>Windows didn't say.</summary>
    Unknown,
}

/// <summary>One place Windows can send sound.</summary>
/// <param name="Id">Windows' own id for it. Not personal and not shown.</param>
/// <param name="IsDefault">Where Windows sends sound unless a program chooses otherwise.</param>
public sealed record SoundOutput(string Id, string Name, OutputKind Kind, OutputState State, bool IsDefault)
{
    /// <summary>From 0 to 1. Null if Windows didn't say.</summary>
    public double? Volume { get; init; }

    public bool? Muted { get; init; }
}

/// <summary>A sound card or other sound device, as Device Manager lists it.</summary>
/// <param name="InstanceId">Device Manager's id for it.</param>
/// <param name="ProblemCode">Device Manager's code: 0 when it's working, 22 when it's been switched off.</param>
public sealed record SoundCard(string InstanceId, string Name, int ProblemCode)
{
    public const int SwitchedOffCode = 22;

    [JsonIgnore]
    public bool IsSwitchedOff => ProblemCode == SwitchedOffCode;
}

/// <summary>A program's own volume, from Windows' volume mixer for the output sound goes to.</summary>
/// <param name="Session">Windows' id for the program's sound while it runs.</param>
public sealed record AppSound(string Session, string Name, double Volume, bool Muted);

/// <summary>
/// Everything the sound checks look at. It's also what goes into a support file, so a PC that the app gets wrong can be
/// turned into a test.
/// </summary>
public sealed record SoundState(IReadOnlyList<SoundOutput> Outputs, IReadOnlyList<SoundCard> Cards, IReadOnlyList<AppSound> Apps, ServiceState Service)
{
    /// <summary>Windows didn't answer when asked for the outputs, so an empty list doesn't mean there are none.</summary>
    public bool OutputsUnknown { get; init; }

    /// <summary>Device Manager didn't answer, so an empty list doesn't mean there are none.</summary>
    public bool CardsUnknown { get; init; }

    [JsonIgnore]
    public SoundOutput? Default => Outputs.FirstOrDefault(o => o.IsDefault && o.State == OutputState.Active);

    [JsonIgnore]
    public IEnumerable<SoundOutput> Active => Outputs.Where(o => o.State == OutputState.Active);
}

/// <summary>Reads and changes Windows' sound settings. Behind an interface so the checks can be tested without a PC.</summary>
public interface ISoundSystem
{
    Task<SoundState> ReadAsync(CancellationToken stop = default);

    /// <summary>Makes it the output for everything: programs, calls and system sounds.</summary>
    bool ChooseOutput(string output);

    /// <param name="volume">From 0 to 1. Null leaves it as it is.</param>
    /// <param name="muted">Null leaves it as it is.</param>
    bool SetOutputVolume(string output, double? volume, bool? muted);

    bool SetAppVolume(string output, string session, double? volume, bool? muted);

    /// <summary>Switches an output on or off in Windows' sound settings.</summary>
    bool SwitchOutput(string output, bool on);
}

/// <summary>Plays a short sound through the default output, so the person can hear whether it works.</summary>
public interface ITestSound
{
    Task PlayAsync();
}
