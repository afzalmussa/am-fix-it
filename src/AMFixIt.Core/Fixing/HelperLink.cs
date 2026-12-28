using System.Text.Json;
using System.Text.Json.Serialization;
using AMFixIt.Core.Logging;

namespace AMFixIt.Core.Fixing;

/// <summary>
/// The window and the part that has permission are two copies of AM Fix It: the window runs as the person, and the
/// other one runs with administrator rights just for one fix. They send each other one line at a time.
/// </summary>
internal sealed record HelperLine
{
    private static readonly JsonSerializerOptions Options = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>From the window: the fix to do. Always the first line.</summary>
    public PermissionRequest? Wanted { get; init; }

    /// <summary>The words of a log line.</summary>
    public string? Text { get; init; }

    public LogLevel? Log { get; init; }

    /// <summary>How it went. Always the last line.</summary>
    public FixOutcome? Done { get; init; }

    public string Write() => JsonSerializer.Serialize(this, Options);

    /// <returns>Null if it isn't a line either side would send.</returns>
    public static HelperLine? Read(string line)
    {
        try
        {
            return JsonSerializer.Deserialize<HelperLine>(line, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

internal sealed class HelperStream(Stream stream) : IDisposable
{
    private readonly StreamReader _reader = new(stream, leaveOpen: true);
    private readonly StreamWriter _writer = new(stream, leaveOpen: true) { AutoFlush = true };
    private readonly Lock _writing = new();

    /// <returns>Null when the other side has gone.</returns>
    public async Task<HelperLine?> ReadAsync()
    {
        try
        {
            while (await _reader.ReadLineAsync().ConfigureAwait(false) is { } line)
            {
                if (HelperLine.Read(line) is { } read)
                {
                    return read;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            // The other side closed. The same as reaching the end.
        }

        return null;
    }

    public void Write(HelperLine line)
    {
        try
        {
            lock (_writing)
            {
                _writer.WriteLine(line.Write());
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            // Nobody's listening any more.
        }
    }

    public void Dispose() => _reader.Dispose();
}

/// <summary>The end with permission. Everything it logs goes to the window, so there's only one log.</summary>
public sealed class HelperEnd : IAppLog
{
    private readonly HelperStream _stream;

    private HelperEnd(Stream stream) => _stream = new HelperStream(stream);

    public string LogDirectory => "";

    public string CurrentLogFile => "";

    /// <summary>Reads the one fix wanted, does it if it's allowed and says how it went.</summary>
    /// <param name="fix">Given this end to log to.</param>
    public static async Task RunAsync(Stream stream, Func<HelperEnd, PermissionRequest, Task<FixOutcome>> fix)
    {
        var end = new HelperEnd(stream);
        using var _ = end._stream;
        if ((await end._stream.ReadAsync().ConfigureAwait(false))?.Wanted is not { } wanted)
        {
            return;
        }

        FixOutcome outcome;
        if (!PermissionRules.IsAllowed(wanted.Kind))
        {
            end.Error($"Refused {wanted.Kind}, which isn't a fix that needs permission.");
            outcome = FixOutcome.Failed;
        }
        else
        {
            try
            {
                outcome = await fix(end, wanted).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                end.Error($"{wanted.Kind} didn't finish.", ex);
                outcome = FixOutcome.Failed;
            }
        }

        end._stream.Write(new HelperLine { Done = outcome });

        // Leave once the window has read the last line and closed its end.
        await Task.WhenAny(end.WaitForCloseAsync(), Task.Delay(TimeSpan.FromSeconds(10))).ConfigureAwait(false);
    }

    public void Write(LogLevel level, string message, Exception? exception = null) =>
        _stream.Write(new HelperLine { Log = level, Text = exception is null ? message : $"{message} {exception}" });

    private async Task WaitForCloseAsync()
    {
        while (await _stream.ReadAsync().ConfigureAwait(false) is not null)
        {
        }
    }
}

/// <summary>The window's end.</summary>
public static class WindowEnd
{
    public static async Task<FixOutcome> RunAsync(Stream stream, PermissionRequest wanted, IAppLog log)
    {
        using var lines = new HelperStream(stream);
        lines.Write(new HelperLine { Wanted = wanted });
        while (await lines.ReadAsync().ConfigureAwait(false) is { } line)
        {
            switch (line)
            {
                case { Log: { } level }:
                    log.Write(level, "With permission: " + line.Text);
                    break;
                case { Done: { } done }:
                    return done;
            }
        }

        log.Error("The part with permission closed before saying how it went.");
        return FixOutcome.LostTouch;
    }
}
