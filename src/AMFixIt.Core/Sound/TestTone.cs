namespace AMFixIt.Core.Sound;

/// <summary>
/// The test sound: two soft notes, rising, about a second long, as a WAV file in memory. Made by the app rather than
/// borrowed from Windows, because Windows' own sounds can be switched off.
/// </summary>
public static class TestTone
{
    public const int SampleRate = 44100;

    public static byte[] Make()
    {
        var notes = new[] { (Frequency: 523.25, Seconds: 0.45), (Frequency: 783.99, Seconds: 0.6) };
        var samples = new List<short>();
        foreach (var (frequency, seconds) in notes)
        {
            var count = (int)(SampleRate * seconds);
            for (var i = 0; i < count; i++)
            {
                // Fades in and out, so there's no click at either end.
                var fade = Math.Min(1.0, Math.Min(i, count - i) / (SampleRate * 0.03));
                samples.Add((short)(Math.Sin(2 * Math.PI * frequency * i / SampleRate) * fade * short.MaxValue * 0.4));
            }
        }

        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        var dataBytes = samples.Count * 2;
        writer.Write("RIFF"u8);
        writer.Write(36 + dataBytes);
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16);
        writer.Write((short)1); // Plain samples.
        writer.Write((short)1); // One channel.
        writer.Write(SampleRate);
        writer.Write(SampleRate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(dataBytes);
        foreach (var sample in samples)
        {
            writer.Write(sample);
        }

        writer.Flush();
        return stream.ToArray();
    }
}
