using System.Text.Json;
using System.Text.Json.Serialization;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Sound;

namespace AMFixIt.Core.Support;

/// <summary>
/// What the app read from Windows, saved as a file the person can send when the app got something wrong. The same file
/// is read back by the tests, so every PC that's sent in becomes a test.
/// Nothing personal goes in: no user names, no network or document names, and Bluetooth devices, which people often name
/// after themselves, become "Bluetooth device 1" and so on.
/// </summary>
public sealed record SupportFile(string App, string Version, string Windows, DateTimeOffset Saved, string Problem)
{
    public const string SoundProblem = "sound";

    /// <summary>A line about the PC, written by whoever turns the file into a test. The app leaves it empty.</summary>
    public string? Note { get; init; }

    public SoundState? Sound { get; init; }

    /// <summary>What the app made of it, so whoever reads the file can see what it said.</summary>
    public IReadOnlyList<SupportFinding>? Found { get; init; }

    internal static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    public static SupportFile ForSound(SoundState state, string version, string windows, DateTimeOffset saved) =>
        new("AM Fix It", version, windows, saved, SoundProblem)
        {
            Sound = Anonymise(state),
            Found = SoundChecker.Check(Anonymise(state)).Select(f => new SupportFinding(f.Id, f.State, f.Fix?.Kind)).ToList(),
        };

    public string Write() => JsonSerializer.Serialize(this, Options);

    /// <returns>Null if it isn't a support file.</returns>
    public static SupportFile? Read(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<SupportFile>(json, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string FileName(string problem, DateTimeOffset saved) => $"AM Fix It {problem} details {saved:yyyy-MM-dd HHmm}.json";

    internal static SoundState Anonymise(SoundState state)
    {
        var bluetooth = state.Outputs.Where(o => o.Kind == OutputKind.Bluetooth).Select(o => o.Name).Where(n => n.Length > 0).Distinct().ToList();
        // A Bluetooth device's name also turns up inside the names of its other parts, such as "... Hands-Free".
        // Longest first, so "AirPods Hands-Free" isn't half replaced as "AirPods".
        var longestFirst = bluetooth.Select((b, i) => (Name: b, Label: $"Bluetooth device {i + 1}")).OrderByDescending(b => b.Name.Length).ToList();
        string Name(string name) => longestFirst.Aggregate(name, (n, b) => n.Replace(b.Name, b.Label, StringComparison.Ordinal));
        return state with
        {
            Outputs = state.Outputs.Select(o => o with { Name = Name(o.Name) }).ToList(),
            Cards = state.Cards.Select(c => c with { Name = Name(c.Name) }).ToList(),
        };
    }
}

/// <summary>One finding, without its wording, so a test can say exactly what was expected.</summary>
public sealed record SupportFinding(string Id, CheckState State, FixKind? Fix);
