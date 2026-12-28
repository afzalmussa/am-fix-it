using System.Globalization;
using System.Text;

namespace AMFixIt.Core.Fixing;

/// <summary>
/// A plain text report of one problem's checks and the fixes made today, for someone helping from elsewhere. It holds
/// only what the screen showed, so nothing more personal than that.
/// </summary>
public static class Report
{
    private static readonly CultureInfo UkEnglish = CultureInfo.GetCultureInfo("en-GB");

    public static string FileName(string problem, DateTimeOffset at) => $"AM Fix It {problem} report {at:yyyy-MM-dd HHmm}.txt";

    public static string Write(string heading, string summary, IReadOnlyList<Finding> found, IEnumerable<HistoryEntry> fixes, string version, string windows, DateTimeOffset at)
    {
        var text = new StringBuilder();
        text.AppendLine($"AM Fix It report: {heading}");
        text.AppendLine($"{at.ToString("d MMMM yyyy, HH:mm", UkEnglish)}. AM Fix It {version} on {windows}.");
        text.AppendLine();
        text.AppendLine(summary);
        text.AppendLine();
        text.AppendLine("What AM Fix It checked");
        text.AppendLine();
        foreach (var finding in found)
        {
            text.AppendLine($"{FixText.StateText(finding.State)}: {finding.Title}");
            text.AppendLine($"  {finding.Detail}");
            if (finding.HandOff is { } next)
            {
                text.AppendLine($"  {next}");
            }
        }

        var today = fixes.Where(f => f.At.Date == at.Date).OrderBy(f => f.At).ToList();
        if (today.Count > 0)
        {
            text.AppendLine();
            text.AppendLine("What AM Fix It changed today");
            text.AppendLine();
            foreach (var fix in today)
            {
                text.AppendLine($"{fix.At.ToString("HH:mm", UkEnglish)} {FixText.HistoryLine(fix)}");
            }
        }

        return text.ToString();
    }
}
