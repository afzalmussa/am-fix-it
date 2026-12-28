using AMFixIt.Core.Fixing;
using AMFixIt.Tests.Support;

namespace AMFixIt.Tests.Fixing;

public class LastFixTests
{
    [Fact]
    public void A_saved_fix_can_be_read_back_after_the_app_closes()
    {
        using var folder = new TempDirectory();
        var step = new UndoStep(FixKind.TurnUpOutput, "spk", "Speakers was unmuted and turned up.", new DateTimeOffset(2026, 12, 28, 11, 0, 0, TimeSpan.Zero)) { Volume = 0.02, Muted = true };

        new LastFix(folder.Combine("deep", "last-fix.json"), new MemoryLog()).Save(step);

        Assert.Equal(step, new LastFix(folder.Combine("deep", "last-fix.json"), new MemoryLog()).Read());
    }

    [Fact]
    public void Nothing_saved_means_nothing_to_undo()
    {
        using var folder = new TempDirectory();

        Assert.Null(new LastFix(folder.Combine("last-fix.json"), new MemoryLog()).Read());
    }

    [Fact]
    public void A_damaged_file_is_logged_and_ignored()
    {
        using var folder = new TempDirectory();
        File.WriteAllText(folder.Combine("last-fix.json"), "{ not json");
        var log = new MemoryLog();

        Assert.Null(new LastFix(folder.Combine("last-fix.json"), log).Read());
        Assert.True(log.Has(Core.Logging.LogLevel.Warning, "last fix"));
    }

    [Fact]
    public void Clearing_forgets_it()
    {
        using var folder = new TempDirectory();
        var last = new LastFix(folder.Combine("last-fix.json"), new MemoryLog());
        last.Save(new UndoStep(FixKind.ChooseOutput, "a", "Moved.", DateTimeOffset.UnixEpoch) { PreviousOutput = "b" });

        last.Clear();

        Assert.Null(last.Read());
    }
}
