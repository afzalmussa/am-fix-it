namespace AMFixIt.Core.Microphone;

/// <summary>Everything the microphone checks say. Kept together so the wording tests read all of it.</summary>
public static class MicText
{
    public const string Heading = "Microphone not working";

    public const string Checking = "Checking your microphone.";

    public const string CouldntRead = "Windows didn't answer when asked about microphones, so nothing could be checked. Click Check again in a moment.";

    public const string TryIt = "Try a call or a recording to make sure.";

    public const string InputsTitle = "Microphones";

    public const string InputsUnknown = "Windows didn't list its microphones, so they couldn't be checked.";

    public const string NoInputs = "Windows can't find a microphone.";

    public const string NoInputsHandOff =
        "If it plugs in, unplug it and plug it in again, into the pink socket or another USB socket. Most desktop PCs have no microphone of their own: a headset or webcam brings one.";

    public const string OnlyUnplugged = "The microphone socket has nothing plugged in.";

    public static string SwitchedOff(string name) => $"{name} is switched off in Windows' sound settings.";

    public const string SwitchOnFix = "Switch it on";

    public static string SwitchOnWhatChanges(string name) => $"AM Fix It will switch {name} back on in Windows' sound settings. You can undo this afterwards.";

    public static string Found(int count) => count == 1 ? "Windows has 1 microphone." : $"Windows has {count} microphones.";

    public const string DefaultTitle = "Which microphone is used";

    public static string DefaultFine(string name) => $"Calls and recordings use {name}.";

    public const string NoDefault = "Windows hasn't chosen a microphone.";

    public static string BetterOne(string current, string better) => $"Calls use {current}, but {better} is connected too. If you meant to use {better}, switch to it.";

    public static string ChooseFix(string name) => $"Use {name}";

    public static string ChooseWhatChanges(string name) => $"AM Fix It will make {name} the microphone calls and recordings use. You can undo this afterwards.";

    public const string LevelTitle = "Microphone level";

    public const string LevelFine = "It's turned up and not muted.";

    public const string Muted = "The microphone is muted in Windows, so nobody can hear you.";

    public const string TooQuiet = "The microphone is turned almost all the way down, so you'll sound very faint.";

    public const string TurnUpFix = "Turn it up";

    public static string TurnUpWhatChanges(string name) => $"AM Fix It will unmute {name} and, if it's very low, set it to half way. You can undo this afterwards.";

    public const string MuteKeyHandOff = "Many headsets and laptops also have a mute button or key of their own, often with a light. Check that too.";

    // Privacy.
    public const string RuleTitle = "A rule on this PC";

    public const string Rule = "A rule set by an organisation or a program stops every app using the microphone. AM Fix It doesn't change rules like this.";

    public const string RuleHandOff = "If this is a work or school PC, ask whoever looks after it. If it's your own PC, a security program may have set it: look in its settings.";

    public const string ForPcTitle = "Microphone access";

    public const string ForPcOff = "Microphone access is switched off for everyone on this PC.";

    public const string ForPcFix = "Switch it on";

    public const string ForPcWhatChanges = "AM Fix It will switch on Microphone access in Settings > Privacy & security > Microphone, for everyone on this PC. Windows will ask for permission first.";

    public const string ForAppsTitle = "Let apps use your microphone";

    public const string ForAppsOff = "Apps aren't allowed to use the microphone.";

    public const string ForAppsWhatChanges = "AM Fix It will switch on \"Let apps access your microphone\". You can undo this afterwards.";

    public const string ForDesktopTitle = "Let programs use your microphone";

    public const string ForDesktopOff = "Programs such as Zoom, Teams and web browsers aren't allowed to use the microphone.";

    public const string ForDesktopWhatChanges = "AM Fix It will switch on \"Let desktop apps access your microphone\". You can undo this afterwards.";

    public const string AllowFix = "Allow it";

    public const string PrivacyFine = "Allowed.";

    public const string PrivacyUnknown = "Allowed, as Windows has never been told otherwise.";

    public static string AppOff(string name) => $"{name} has been stopped from using the microphone.";

    public static string AppWhatChanges(string name) => $"AM Fix It will let {name} use the microphone again. You can undo this afterwards.";

    public const string SoundSettings = "Open sound settings";

    public const string PrivacySettings = "Open microphone privacy settings";

    public const string PrivacySettingsAddress = "ms-settings:privacy-microphone";

    // What Undo will put back.
    public static string Moved(string to, string from) => $"The microphone was changed from {from} to {to}.";

    public static string TurnedUp(string name) => $"{name} was unmuted and turned up.";

    public static string SwitchedOn(string name) => $"{name} was switched on.";

    public const string AppsAllowed = "Apps were allowed to use the microphone.";

    public const string DesktopAllowed = "Programs were allowed to use the microphone.";

    public static string AppAllowed(string name) => $"{name} was allowed to use the microphone.";
}
