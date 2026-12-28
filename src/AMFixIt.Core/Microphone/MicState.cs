using System.Text.Json.Serialization;
using AMFixIt.Core.Privacy;
using AMFixIt.Core.Sound;

namespace AMFixIt.Core.Microphone;

/// <summary>Everything the microphone checks look at. Microphones are Windows' sound inputs, read the same way as outputs.</summary>
public sealed record MicState(IReadOnlyList<SoundOutput> Inputs, ServiceState Service, PrivacyState Privacy)
{
    public bool InputsUnknown { get; init; }

    [JsonIgnore]
    public SoundOutput? Default => Inputs.FirstOrDefault(i => i.IsDefault && i.State == OutputState.Active);
}

public interface IMicSystem
{
    Task<MicState> ReadAsync(CancellationToken stop = default);
}
