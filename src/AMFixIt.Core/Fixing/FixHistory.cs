using System.Text.Json;
using System.Text.Json.Serialization;
using AMFixIt.Core.Logging;

namespace AMFixIt.Core.Fixing;

/// <summary>One fix that was made, or tried.</summary>
/// <param name="Problem">The problem's short name, such as "sound".</param>
/// <param name="Title">The check's title, such as "Volume".</param>
/// <param name="Worked">True when checking again showed it fixed.</param>
public sealed record HistoryEntry(DateTimeOffset At, string Problem, string Title, FixKind Kind, FixOutcome Outcome, bool Worked)
{
    public UndoStep? Undo { get; init; }

    public bool Undone { get; init; }

    [JsonIgnore]
    public bool CanUndo => Undo is not null && !Undone;
}

/// <summary>
/// Every fix, kept in a small file. The free version only shows the last one, through Undo. Pro shows them all and can
/// undo any that can be undone. The oldest go once there are more than <see cref="Keep"/>.
/// </summary>
public sealed class FixHistory(string path, IAppLog log)
{
    public const int Keep = 200;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly Lock _lock = new();

    /// <summary>Newest first.</summary>
    public IReadOnlyList<HistoryEntry> Read()
    {
        lock (_lock)
        {
            return Load().OrderByDescending(e => e.At).ToList();
        }
    }

    public void Add(HistoryEntry entry)
    {
        lock (_lock)
        {
            var all = Load();
            all.Add(entry);
            Save(all.OrderByDescending(e => e.At).Take(Keep).ToList());
        }
    }

    /// <summary>Marks the fix with this undo step as undone, so it isn't offered again.</summary>
    public void MarkUndone(UndoStep step)
    {
        lock (_lock)
        {
            Save(Load().Select(e => e.Undo == step ? e with { Undone = true } : e).ToList());
        }
    }

    private List<HistoryEntry> Load()
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<List<HistoryEntry>>(File.ReadAllText(path), Options) ?? [] : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            log.Warning("Couldn't read the list of past fixes.", ex);
            return [];
        }
    }

    private void Save(List<HistoryEntry> entries)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(entries, Options));
            File.Move(temporary, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.Warning("Couldn't save the list of past fixes.", ex);
        }
    }
}
