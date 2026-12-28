using System.IO;
using System.Media;
using AMFixIt.Core.Sound;

namespace AMFixIt.Services;

/// <summary>Plays the test sound through whichever output Windows is using now.</summary>
public sealed class WindowsTestSound : ITestSound
{
    public Task PlayAsync() => Task.Run(() =>
    {
        using var stream = new MemoryStream(TestTone.Make());
        using var player = new SoundPlayer(stream);
        player.PlaySync();
    });
}
