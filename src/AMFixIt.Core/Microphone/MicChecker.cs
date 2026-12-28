using AMFixIt.Core.Camera;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Sound;

namespace AMFixIt.Core.Microphone;

/// <summary>Decides why the microphone won't work: the sound service, the microphones, the level, then the privacy switches.</summary>
public static class MicChecker
{
    public const string ServiceId = "mic.service";
    public const string InputsId = "mic.inputs";
    public const string DefaultId = "mic.default";
    public const string LevelId = "mic.level";
    public const string RuleId = "mic.rule";
    public const string ForPcId = "mic.pc";
    public const string ForAppsId = "mic.apps";
    public const string ForDesktopId = "mic.desktop";
    public const string AppIdPrefix = "mic.app.";

    public static IReadOnlyList<Finding> Check(MicState state)
    {
        var found = new List<Finding>();
        if (state.Service == ServiceState.Stopped)
        {
            found.Add(new Finding(ServiceId, CheckState.Problem, SoundText.ServiceTitle, SoundText.ServiceStopped,
                new FixOffer(FixKind.RestartSoundService, null, SoundText.ServiceFix, SoundText.ServiceWhatChanges, NeedsPermission: true)));
            return found;
        }

        if (Inputs(state) is { } broken)
        {
            found.Add(broken);
            return found;
        }

        var active = state.Inputs.Where(i => i.State == OutputState.Active).ToList();
        found.Add(new Finding(InputsId, CheckState.Fine, MicText.InputsTitle, MicText.Found(active.Count)));
        var best = active.OrderBy(i => i.Kind is OutputKind.Headset or OutputKind.Bluetooth ? 0 : 1).First();
        switch (state.Default)
        {
            case null:
                found.Add(new Finding(DefaultId, CheckState.Problem, MicText.DefaultTitle, MicText.NoDefault, Choose(best)));
                return found;
            case var current when current.Kind is not (OutputKind.Headset or OutputKind.Bluetooth) && best.Kind is OutputKind.Headset or OutputKind.Bluetooth:
                found.Add(new Finding(DefaultId, CheckState.WorthALook, MicText.DefaultTitle, MicText.BetterOne(current.Name, best.Name), Choose(best)));
                break;
            case var current:
                found.Add(new Finding(DefaultId, CheckState.Fine, MicText.DefaultTitle, MicText.DefaultFine(current.Name)));
                break;
        }

        var used = state.Default;
        found.Add(used is { Muted: true } or { Volume: < SoundChecker.TooQuiet }
            ? new Finding(LevelId, CheckState.Problem, MicText.LevelTitle, used.Muted == true ? MicText.Muted : MicText.TooQuiet,
                new FixOffer(FixKind.TurnUpInput, used.Id, MicText.TurnUpFix, MicText.TurnUpWhatChanges(used.Name)), MicText.MuteKeyHandOff)
            : new Finding(LevelId, CheckState.Fine, MicText.LevelTitle, MicText.LevelFine, HandOff: MicText.MuteKeyHandOff));

        found.AddRange(Privacy(state));
        return found;
    }

    private static Finding? Inputs(MicState state)
    {
        if (state.InputsUnknown)
        {
            return new Finding(InputsId, CheckState.CantTell, MicText.InputsTitle, MicText.InputsUnknown);
        }

        if (state.Inputs.Any(i => i.State == OutputState.Active))
        {
            return null;
        }

        if (state.Inputs.FirstOrDefault(i => i.State == OutputState.SwitchedOff) is { } off)
        {
            return new Finding(InputsId, CheckState.Problem, MicText.InputsTitle, MicText.SwitchedOff(off.Name),
                new FixOffer(FixKind.SwitchOnInput, off.Id, MicText.SwitchOnFix, MicText.SwitchOnWhatChanges(off.Name)));
        }

        return new Finding(InputsId, CheckState.Problem, MicText.InputsTitle,
            state.Inputs.Any(i => i.State == OutputState.Unplugged) ? MicText.OnlyUnplugged : MicText.NoInputs, HandOff: MicText.NoInputsHandOff);
    }

    private static FixOffer Choose(SoundOutput input) => new(FixKind.ChooseInput, input.Id, MicText.ChooseFix(input.Name), MicText.ChooseWhatChanges(input.Name));

    private static IEnumerable<Finding> Privacy(MicState state)
    {
        var privacy = state.Privacy;
        if (privacy.BlockedByRule)
        {
            yield return new Finding(RuleId, CheckState.Problem, MicText.RuleTitle, MicText.Rule, HandOff: MicText.RuleHandOff);
            yield break;
        }

        if (privacy.ForPc == Access.Denied)
        {
            yield return new Finding(ForPcId, CheckState.Problem, MicText.ForPcTitle, MicText.ForPcOff,
                new FixOffer(FixKind.AllowMicrophoneForPc, null, MicText.ForPcFix, MicText.ForPcWhatChanges, NeedsPermission: true));
            yield break;
        }

        yield return Switch(ForAppsId, MicText.ForAppsTitle, privacy.ForApps, MicText.ForAppsOff, FixKind.AllowMicrophoneForApps, MicText.ForAppsWhatChanges);
        if (privacy.ForApps == Access.Denied)
        {
            yield break;
        }

        yield return Switch(ForDesktopId, MicText.ForDesktopTitle, privacy.ForDesktopApps, MicText.ForDesktopOff, FixKind.AllowMicrophoneForDesktopApps, MicText.ForDesktopWhatChanges);
        foreach (var app in privacy.DeniedApps)
        {
            yield return new Finding(AppIdPrefix + app.Id, CheckState.WorthALook, app.Name, MicText.AppOff(app.Name),
                new FixOffer(FixKind.AllowMicrophoneForApp, app.Id, MicText.AllowFix, MicText.AppWhatChanges(app.Name)));
        }
    }

    private static Finding Switch(string id, string title, Access access, string off, FixKind kind, string whatChanges) => access switch
    {
        Access.Denied => new Finding(id, CheckState.Problem, title, off, new FixOffer(kind, null, MicText.AllowFix, whatChanges)),
        Access.Allowed => new Finding(id, CheckState.Fine, title, MicText.PrivacyFine),
        _ => new Finding(id, CheckState.Fine, title, MicText.PrivacyUnknown),
    };
}
