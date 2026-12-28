namespace AMFixIt.Core.Sound;

/// <summary>Everything the sound checks say. Kept together so the wording tests read all of it.</summary>
public static class SoundText
{
    public const string Heading = "No sound";

    public const string Checking = "Checking your sound settings.";

    public const string CouldntRead = "Windows didn't answer when asked about sound, so nothing could be checked. Close any program that's playing sound and click Check again.";

    public static string Summary(int toFix, int toLook, int cantTell) => (toFix, toLook, cantTell) switch
    {
        (0, 0, 0) => "Nothing wrong found in the things we checked. Play a test sound to make sure you can hear it.",
        (0, 0, _) => "Nothing wrong found, but some things couldn't be checked. Play a test sound to see whether you can hear it.",
        (0, _, _) => Things(toLook) + " worth a look. Each one says what it means.",
        _ => Things(toFix) + " to fix. Click Fix next to each one, starting at the top.",
    };

    private static string Things(int count) => count == 1 ? "1 thing" : $"{count} things";

    // Windows' sound service.
    public const string ServiceTitle = "Windows' sound service";

    public const string ServiceRunning = "It's running.";

    public const string ServiceStopped = "It has stopped, so nothing on this PC can play sound. Restarting it usually brings sound back.";

    public const string ServiceUnknown = "Windows didn't say whether it's running.";

    public const string ServiceFix = "Restart it";

    public const string ServiceWhatChanges =
        "AM Fix It will restart Windows' two sound services. Any sound that's playing will stop for a moment. Windows will ask for permission first.";

    // Sound devices in Device Manager.
    public const string CardsTitle = "Sound devices";

    public const string CardsUnknown = "Device Manager didn't answer, so the sound devices couldn't be checked.";

    public const string CardsFine = "Every sound device on this PC is switched on and working.";

    public const string NoCardsTitle = "No sound device found";

    public const string NoCards = "Windows can't see any sound device on this PC.";

    public const string NoCardsHandOff =
        "If you use speakers or headphones that plug in by USB, unplug them and plug them in again. Otherwise the sound driver may be missing: AM Update can look for one, or use the support page of the company that made your PC.";

    public static string CardOffTitle(string name) => $"{name} is switched off";

    public const string CardOff = "It has been switched off in Device Manager, so Windows can't use it.";

    public const string CardOffFix = "Switch it on";

    public static string CardOffWhatChanges(string name) =>
        $"AM Fix It will switch {name} back on, the same as choosing Enable in Device Manager. Windows will ask for permission first.";

    public static string CardBrokenTitle(string name) => $"{name} isn't working";

    public static string CardBroken(int code) => $"Device Manager says there's a problem with it (code {code}). This is usually its driver.";

    public const string CardBrokenHandOff =
        "Restart the PC first. If that doesn't help, AM Update can look for a newer driver, or use the support page of the company that made your PC.";

    // Outputs.
    public const string OutputsTitle = "Speakers and headphones";

    public const string OutputsUnknown = "Windows didn't answer when asked for its speakers and headphones, so they couldn't be checked. Click Check again in a moment.";

    public static string OutputsFine(int count) => count == 1 ? "Windows has 1 place it can send sound." : $"Windows has {count} places it can send sound.";

    public const string NoOutputTitle = "Nothing to play sound through";

    public static string OutputOff(string name) => $"{name} has been switched off in Windows' sound settings.";

    public const string OutputOffFix = "Switch it on";

    public static string OutputOffWhatChanges(string name) => $"AM Fix It will switch {name} back on in Windows' sound settings.";

    public const string Unplugged = "Windows can see a socket for speakers or headphones, but nothing is plugged into it.";

    public const string UnpluggedHandOff =
        "Check the cable is pushed all the way into the right socket. On a desktop PC it's usually the green one at the back. If they plug in by USB, try a different USB socket.";

    public const string NoOutput = "Windows can't find any speakers or headphones.";

    public const string NoOutputHandOff =
        "Plug in your speakers or headphones, or switch on your Bluetooth headphones, then click Check again.";

    // Where sound goes.
    public const string DefaultTitle = "Where sound goes";

    public static string DefaultFine(string name) => $"Sound is going to {name}.";

    public const string NoDefault = "Windows hasn't chosen anywhere to send sound.";

    public static string ChooseFix(string name) => $"Use {name}";

    public static string ChooseWhatChanges(string name) => $"AM Fix It will send all sound to {name}. You can undo this afterwards.";

    public static string GoingToScreen(string screen, string other) =>
        $"Sound is going to {screen}. Many monitors have no speakers, so you won't hear anything. If you want sound from {other} instead, switch to it.";

    public static string HeadphonesNotUsed(string headphones, string current) =>
        $"{headphones} are connected, but sound is going to {current}. If you expected to hear it in your headphones, switch to them.";

    // Volume.
    public const string VolumeTitle = "Volume";

    public static string VolumeFine(int percent) => $"Volume is at {percent}% and sound isn't muted.";

    public static string Muted(string name) => $"Sound to {name} is muted.";

    public static string TooQuiet(string name, int percent) => $"Volume for {name} is at {percent}%, which is too quiet to hear.";

    public const string VolumeUnknown = "Windows didn't say what the volume is.";

    public const string TurnUpFix = "Turn it up";

    public static string TurnUpWhatChanges(string name) => $"AM Fix It will unmute {name} and, if it's very quiet, set the volume to half way. You can undo this afterwards.";

    // Programs.
    public const string AppsTitle = "Programs";

    public const string AppsFine = "No program has been muted or turned right down in Windows' volume mixer.";

    public static string AppMutedTitle(string name) => $"{name} is muted";

    public static string AppQuietTitle(string name) => $"{name} is turned right down";

    public const string AppQuiet = "Windows' volume mixer has its own volume for each program, and this one is too quiet to hear.";

    public static string AppMuted(string name) => $"Windows' volume mixer has muted {name}, so you won't hear it even with the volume up.";

    public static string AppWhatChanges(string name) => $"AM Fix It will unmute {name} in Windows' volume mixer and, if it's very quiet, turn it up. You can undo this afterwards.";

    // Test sound and what to do after.
    public const string TestSound = "Play a test sound";

    public const string HeardHeading = "Did you hear it?";

    public const string HeardBody = "AM Fix It played a short sound through the output that's chosen at the moment.";

    public const string HeardYes = "Yes, I heard it";

    public const string HeardNo = "No";

    public const string HeardIt = "Good, sound is working.";

    public const string NotHeard =
        "Windows sent the sound but you didn't hear it, so the fault is probably outside Windows. Check that the speakers are switched on and their own volume knob is turned up, " +
        "and that the cable is plugged in properly. Try headphones to see whether the speakers are the problem. If nothing works, AM Update can look for a newer sound driver.";

    public const string SoundSettings = "Open sound settings";

    public const string SoundSettingsAddress = "ms-settings:sound";

    // What Undo will put back.
    public static string TurnedUp(string name) => $"{name} was unmuted and turned up.";

    public static string SwitchedOn(string name) => $"{name} was switched on.";

    public static string Moved(string to, string from) => $"Sound was moved from {from} to {to}.";

    public const string Undo = "Undo";

    public const string UndoFailed = "Windows didn't put it back. If it was a program's sound, the program may have closed.";

    public const string Undone = "Put back as it was.";
}

