using System.Text.Json;
using System.Text.Json.Serialization;
using AMFixIt.Core.Bluetooth;
using AMFixIt.Core.Camera;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Internet;
using AMFixIt.Core.Microphone;
using AMFixIt.Core.Printing;
using AMFixIt.Core.Sound;

namespace AMFixIt.Core.Support;

/// <summary>
/// What the app read from Windows, saved as a file the person can send when the app got something wrong. The same file
/// is read back by the tests, so every PC that's sent in becomes a test.
/// Nothing personal goes in: no user names, no network or document names, and Bluetooth devices, which people often name
/// after themselves, become "Bluetooth device 1" and so on.
/// </summary>
public sealed partial record SupportFile(string App, string Version, string Windows, DateTimeOffset Saved, string Problem)
{
    public const string SoundProblem = "sound";
    public const string PrinterProblem = "printer";
    public const string InternetProblem = "internet";
    public const string CameraProblem = "camera";
    public const string MicrophoneProblem = "microphone";
    public const string BluetoothProblem = "bluetooth";

    /// <summary>A line about the PC, written by whoever turns the file into a test. The app leaves it empty.</summary>
    public string? Note { get; init; }

    public SoundState? Sound { get; init; }

    public PrinterState? Printer { get; init; }

    /// <summary>Wi-Fi network names and addresses are never read into this, so there's nothing to take out.</summary>
    public NetState? Internet { get; init; }

    /// <summary>Programs are kept by name only, never their full path, which can hold the person's user name.</summary>
    public CameraState? Camera { get; init; }

    public MicState? Microphone { get; init; }

    /// <summary>Paired devices are often named after their owner, so they become "Bluetooth device 1" and so on.</summary>
    public BluetoothState? Bluetooth { get; init; }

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

    public static SupportFile ForPrinter(PrinterState state, string version, string windows, DateTimeOffset saved) =>
        new("AM Fix It", version, windows, saved, PrinterProblem)
        {
            Printer = Anonymise(state),
            Found = PrinterChecker.Check(Anonymise(state)).Select(f => new SupportFinding(f.Id, f.State, f.Fix?.Kind)).ToList(),
        };

    public static SupportFile ForInternet(NetState state, string version, string windows, DateTimeOffset saved) =>
        new("AM Fix It", version, windows, saved, InternetProblem)
        {
            Internet = state,
            Found = NetChecker.Check(state).Select(f => new SupportFinding(f.Id, f.State, f.Fix?.Kind)).ToList(),
        };

    public static SupportFile ForCamera(CameraState state, string version, string windows, DateTimeOffset saved) =>
        new("AM Fix It", version, windows, saved, CameraProblem)
        {
            Camera = state,
            Found = CameraChecker.Check(state).Select(f => new SupportFinding(f.Id, f.State, f.Fix?.Kind)).ToList(),
        };

    public static SupportFile ForMicrophone(MicState state, string version, string windows, DateTimeOffset saved)
    {
        var clean = state with { Inputs = Anonymise(new SoundState(state.Inputs, [], [], state.Service)).Outputs };
        return new("AM Fix It", version, windows, saved, MicrophoneProblem)
        {
            Microphone = clean,
            Found = MicChecker.Check(clean).Select(f => new SupportFinding(f.Id, f.State, f.Fix?.Kind)).ToList(),
        };
    }

    public static SupportFile ForBluetooth(BluetoothState state, string version, string windows, DateTimeOffset saved)
    {
        var clean = state with { Paired = state.Paired.Select((d, i) => d with { Name = $"Bluetooth device {i + 1}" }).ToList() };
        return new("AM Fix It", version, windows, saved, BluetoothProblem)
        {
            Bluetooth = clean,
            Found = BluetoothChecker.Check(clean).Select(f => new SupportFinding(f.Id, f.State, f.Fix?.Kind)).ToList(),
        };
    }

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

public sealed partial record SupportFile
{
    /// <summary>
    /// Shared printers are named after the PC they're on, which is often named after a person, and network ports carry the
    /// home network's addresses. Both go. The printer's own name stays, since it's usually the maker and model.
    /// </summary>
    internal static PrinterState Anonymise(PrinterState state)
    {
        var servers = state.Printers.Select(p => ServerOf(p.Name)).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        string Name(string name) => ServerOf(name) is { } server
            ? $@"\\PC {servers.FindIndex(s => s.Equals(server, StringComparison.OrdinalIgnoreCase)) + 1}" + name[(2 + server.Length)..]
            : name;
        return state with
        {
            Printers = state.Printers.Select(p => p with
            {
                Name = Name(p.Name),
                Port = p.HasNetworkAddress || ServerOf(p.Name) is not null ? "network port" : p.Port,
            }).ToList(),
        };
    }

    private static string? ServerOf(string name)
    {
        if (!name.StartsWith(@"\\", StringComparison.Ordinal))
        {
            return null;
        }

        var end = name.IndexOf('\\', 2);
        return end > 2 ? name[2..end] : null;
    }
}

/// <summary>One finding, without its wording, so a test can say exactly what was expected.</summary>
public sealed record SupportFinding(string Id, CheckState State, FixKind? Fix);
