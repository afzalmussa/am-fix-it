using System.Text.Json;
using System.Text.Json.Serialization;
using AMFixIt.Core.Logging;

namespace AMFixIt.Core.Fixing;

/// <summary>
/// Remembers the last fix that can be undone, in a small file, so Undo still works after the app is closed and opened
/// again. Only the last one: a new fix replaces it.
/// </summary>
public sealed class LastFix(string path, IAppLog log)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public UndoStep? Read()
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<UndoStep>(File.ReadAllText(path), Options) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            log.Warning("Couldn't read the last fix, so there's nothing to undo.", ex);
            return null;
        }
    }

    public void Save(UndoStep step)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(step, Options));
            File.Move(temporary, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.Warning("Couldn't save the last fix, so it can't be undone after the app closes.", ex);
        }
    }

    public void Clear()
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.Warning("Couldn't forget the last fix.", ex);
        }
    }
}
