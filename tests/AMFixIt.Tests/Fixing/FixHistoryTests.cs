using AMFixIt.Core.Fixing;
using AMFixIt.Tests.Support;

namespace AMFixIt.Tests.Fixing;

public class FixHistoryTests
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Fixes_are_kept_newest_first_and_survive_a_restart()
    {
        using var folder = new TempDirectory();
        var path = Path.Combine(folder.Path, "history.json");
        var history = new FixHistory(path, new MemoryLog());
        var step = new UndoStep(FixKind.ChoosePrinter, "HP", "Documents were moved.", Noon) { PreviousPrinter = "PDF" };

        history.Add(new HistoryEntry(Noon, "printer", "Where documents go", FixKind.ChoosePrinter, FixOutcome.Done, true) { Undo = step });
        history.Add(new HistoryEntry(Noon.AddMinutes(5), "sound", "Volume", FixKind.TurnUpOutput, FixOutcome.Done, false));

        var read = new FixHistory(path, new MemoryLog()).Read();
        Assert.Equal(["Volume", "Where documents go"], read.Select(e => e.Title));
        Assert.True(read[1].CanUndo);

        history.MarkUndone(step);
        Assert.False(history.Read()[1].CanUndo);
        Assert.True(history.Read()[1].Undone);
    }

    [Fact]
    public void Only_the_newest_are_kept()
    {
        using var folder = new TempDirectory();
        var history = new FixHistory(Path.Combine(folder.Path, "history.json"), new MemoryLog());

        for (var i = 0; i < FixHistory.Keep + 5; i++)
        {
            history.Add(new HistoryEntry(Noon.AddMinutes(i), "sound", $"Fix {i}", FixKind.TurnUpOutput, FixOutcome.Done, true));
        }

        var read = history.Read();
        Assert.Equal(FixHistory.Keep, read.Count);
        Assert.Equal($"Fix {FixHistory.Keep + 4}", read[0].Title);
    }

    [Fact]
    public void A_broken_file_reads_as_no_fixes()
    {
        using var folder = new TempDirectory();
        var path = Path.Combine(folder.Path, "history.json");
        File.WriteAllText(path, "{ broken");

        Assert.Empty(new FixHistory(path, new MemoryLog()).Read());
    }

    [Fact]
    public void The_report_lists_the_checks_and_todays_fixes_only()
    {
        var found = new[]
        {
            new Finding("a", CheckState.Fine, "Volume", "It's at 60."),
            new Finding("b", CheckState.Problem, "Windows' sound service", "It has stopped.", HandOff: "Restart the PC."),
        };
        var fixes = new[]
        {
            new HistoryEntry(Noon, "sound", "Volume", FixKind.TurnUpOutput, FixOutcome.Done, true),
            new HistoryEntry(Noon.AddDays(-3), "sound", "Old fix", FixKind.TurnUpOutput, FixOutcome.Done, true),
        };

        var text = Report.Write("No sound", "1 thing to fix.", found, fixes, "0.6.0", "Windows 11", Noon.AddHours(1));

        Assert.Contains("AM Fix It report: No sound", text, StringComparison.Ordinal);
        Assert.Contains("Needs fixing: Windows' sound service", text, StringComparison.Ordinal);
        Assert.Contains("  Restart the PC.", text, StringComparison.Ordinal);
        Assert.Contains("Fixed: Volume", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Old fix", text, StringComparison.Ordinal);
        Assert.Equal("AM Fix It sound report 2026-12-28 1300.txt", Report.FileName("sound", Noon.AddHours(1)));
    }
}
