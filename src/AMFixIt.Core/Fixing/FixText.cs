using AMFixIt.Core.Bluetooth;
using AMFixIt.Core.Microphone;
using AMFixIt.Core.Sound;

namespace AMFixIt.Core.Fixing;

/// <summary>What the app says around a fix, whatever the problem. Kept together so the wording tests read all of it.</summary>
public static class FixText
{
    public const string Tagline = "Find out why something on your PC isn't working, and fix it";

    public const string PickerHeading = "What's wrong?";

    public const string PickerIntro =
        "Choose the problem. AM Fix It checks the likely causes one by one, tells you what it found and asks before it changes anything.";

    public const string NotReady = "Not ready yet";

    public const string ProScreen = "Pro";

    public const string Back = "Back";

    public const string CheckAgain = "Check again";

    public const string NotNow = "Not now";

    public const string FixHeading = "Fix this?";

    /// <param name="tryIt">What to do to make sure, such as "Play a test sound to make sure you can hear it."</param>
    public static string Summary(IReadOnlyList<Finding> found, string tryIt)
    {
        var toFix = found.Count(f => f.State == CheckState.Problem);
        var toLook = found.Count(f => f.State == CheckState.WorthALook);
        var cantTell = found.Count(f => f.State == CheckState.CantTell);
        return (toFix, toLook, cantTell) switch
        {
            (0, 0, 0) => "Nothing wrong found in the things we checked. " + tryIt,
            (0, 0, _) => "Nothing wrong found, but some things couldn't be checked. " + tryIt,
            (0, _, _) => Things(toLook) + " worth a look. Each one says what it means.",
            _ => Things(toFix) + " to fix. Click Fix next to each one, starting at the top.",
        };
    }

    private static string Things(int count) => count == 1 ? "1 thing" : $"{count} things";

    public const string Undone = "Put back as it was.";

    public const string UndoFailed = "Windows didn't put it back. If it was a program's sound, the program may have closed.";

    public const string Undo = "Undo";

    public const string ActionFailed = "That didn't work. The details are in the log.";

    public static string StateText(CheckState state) => state switch
    {
        CheckState.Fine => "Looks fine",
        CheckState.Problem => "Needs fixing",
        CheckState.WorthALook => "Worth a look",
        _ => "Couldn't check",
    };

    public static string Fixed(string title) => $"Fixed: {title}. AM Fix It checked again and it now looks fine.";

    public static string NotFixed(string title) => $"The change was made, but checking again shows {title} still isn't right.";

    public const string Refused = "Nothing was changed, because Windows wasn't given permission. Click Fix again and choose Yes when Windows asks.";

    public const string Failed = "Windows wouldn't make that change. You can try it yourself in Windows' settings.";

    public const string LostTouch = "The fix stopped answering before it said how it went. Click Check again to see whether it worked.";

    public const string DryRun = "Test mode is on, so nothing was changed.";

    public const string PermissionNote = "Windows will ask for permission";

    public const string SaveDetails = "Save details for support";

    public const string SaveDetailsHeading = "Save details for support";

    public static string Saved(string file) =>
        $"Saved {file}. It lists what AM Fix It read from Windows, with nothing personal in it. If the app got something wrong, attach it to an email to {SupportEmail}.";

    public const string SaveFailed = "The file couldn't be saved there. Try your Documents folder.";

    // Fix it for me (Pro).
    public const string FixAll = "Fix it for me";

    public const string FixAllHeading = "Fix everything?";

    public const string FixAllBody =
        "AM Fix It will fix each problem it finds, one at a time, checking again after each one, and stop if anything doesn't go to plan. " +
        "Windows may ask for permission more than once. Things marked \"Worth a look\" are left alone, as they may be how you want them.";

    public const string FixAllYes = "Fix everything";

    public static string FixedAll(IReadOnlyList<string> fixedTitles, IReadOnlyList<string> stillWrong) => (fixedTitles.Count, stillWrong.Count) switch
    {
        (0, 0) => "There was nothing AM Fix It could fix here.",
        (_, 0) => $"Fixed: {string.Join(", ", fixedTitles)}. AM Fix It checked again and everything it could fix now looks fine.",
        (0, _) => $"AM Fix It tried, but {string.Join(", ", stillWrong)} still isn't right. Look at each line for what to try next.",
        _ => $"Fixed: {string.Join(", ", fixedTitles)}. {string.Join(", ", stillWrong)} still isn't right. Look at that line for what to try next.",
    };

    // Report (Pro).
    public const string SaveReport = "Save a report";

    public const string SaveReportHeading = "Save a report";

    public static string ReportSaved(string file) =>
        $"Saved {file}. It says what AM Fix It found and what it changed, in words anyone can read. You can email it to whoever helps you with your PC.";

    // History (Pro).
    public const string History = "Past fixes";

    public const string HistoryEmpty = "No fixes yet.";

    public static string HistoryLine(HistoryEntry entry) =>
        $"{(entry.Worked ? "Fixed" : entry.Outcome == FixOutcome.Done ? "Tried" : "Didn't happen")}: {entry.Title}" + (entry.Undone ? " (undone)" : "");

    public const string SupportEmail = "contact@amsoftware.uk";

    public static class Problems
    {
        public const string Sound = SoundText.Heading;

        public const string SoundDescription = "Nothing comes out of the speakers or headphones.";

        public const string Printer = "Printer won't print";

        public const string PrinterDescription = "Documents get stuck, or nothing happens when you print.";

        public const string Internet = "No Wi-Fi or internet";

        public const string InternetDescription = "Web pages won't load, or the PC won't connect.";

        public const string Camera = "Camera not working";

        public const string CameraDescription = "Video calls show a black picture, or no camera is found.";

        public const string Microphone = MicText.Heading;

        public const string MicrophoneDescription = "People on calls can't hear you, or no microphone is found.";

        public const string Bluetooth = BluetoothText.Heading;

        public const string BluetoothDescription = "Headphones, a mouse or a speaker won't connect.";
    }
}
