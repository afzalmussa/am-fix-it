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

    public const string Back = "Back";

    public const string CheckAgain = "Check again";

    public const string NotNow = "Not now";

    public const string FixHeading = "Fix this?";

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
        $"Saved {file}. It lists what AM Fix It read about your sound, with nothing personal in it. If the app got something wrong, attach it to an email to {SupportEmail}.";

    public const string SaveFailed = "The file couldn't be saved there. Try your Documents folder.";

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
    }
}
