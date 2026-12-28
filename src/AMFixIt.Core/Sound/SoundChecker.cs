using AMFixIt.Core.Fixing;

namespace AMFixIt.Core.Sound;

/// <summary>
/// Decides what's wrong with sound from what Windows said. No Windows calls here, so every case can be tested from a
/// recorded state. The checks run from the likeliest cause to the least likely, and a check that depends on an earlier
/// one says so rather than guessing.
/// </summary>
public static class SoundChecker
{
    public const string ServiceId = "sound.service";
    public const string CardsId = "sound.devices";
    public const string OutputsId = "sound.outputs";
    public const string DefaultId = "sound.default";
    public const string VolumeId = "sound.volume";
    public const string AppsId = "sound.apps";

    /// <summary>Below this the sound is too quiet to hear, from 0 to 1.</summary>
    public const double TooQuiet = 0.05;

    /// <summary>What "Turn it up" sets a very quiet volume to.</summary>
    public const double HalfWay = 0.5;

    public static IReadOnlyList<Finding> Check(SoundState state)
    {
        var found = new List<Finding> { Service(state) };
        found.AddRange(Cards(state));
        found.Add(Outputs(state));
        if (state.Active.Any())
        {
            found.Add(Default(state));
        }

        if (state.Default is { } output)
        {
            found.Add(Volume(output));
            found.AddRange(Apps(state, output));
        }

        return found;
    }

    private static Finding Service(SoundState state) => state.Service switch
    {
        ServiceState.Running => new Finding(ServiceId, CheckState.Fine, SoundText.ServiceTitle, SoundText.ServiceRunning),
        ServiceState.Stopped => new Finding(ServiceId, CheckState.Problem, SoundText.ServiceTitle, SoundText.ServiceStopped,
            new FixOffer(FixKind.RestartSoundService, null, SoundText.ServiceFix, SoundText.ServiceWhatChanges, NeedsPermission: true)),
        _ => new Finding(ServiceId, CheckState.CantTell, SoundText.ServiceTitle, SoundText.ServiceUnknown),
    };

    private static IEnumerable<Finding> Cards(SoundState state)
    {
        if (state.CardsUnknown)
        {
            yield return new Finding(CardsId, CheckState.CantTell, SoundText.CardsTitle, SoundText.CardsUnknown);
            yield break;
        }

        if (state.Cards.Count == 0)
        {
            // Some PCs only list their sound outputs, so no card on its own isn't a problem.
            if (state.Outputs.Count == 0 && !state.OutputsUnknown)
            {
                yield return new Finding(CardsId, CheckState.Problem, SoundText.NoCardsTitle, SoundText.NoCards, HandOff: SoundText.NoCardsHandOff);
            }

            yield break;
        }

        var anyProblem = false;
        foreach (var card in state.Cards.Where(c => c.ProblemCode != 0))
        {
            anyProblem = true;
            var id = $"{CardsId}:{card.InstanceId}";
            yield return card.IsSwitchedOff
                ? new Finding(id, CheckState.Problem, SoundText.CardOffTitle(card.Name), SoundText.CardOff,
                    new FixOffer(FixKind.SwitchOnDevice, card.InstanceId, SoundText.CardOffFix, SoundText.CardOffWhatChanges(card.Name), NeedsPermission: true))
                : new Finding(id, CheckState.Problem, SoundText.CardBrokenTitle(card.Name), SoundText.CardBroken(card.ProblemCode), HandOff: SoundText.CardBrokenHandOff);
        }

        if (!anyProblem)
        {
            yield return new Finding(CardsId, CheckState.Fine, SoundText.CardsTitle, SoundText.CardsFine);
        }
    }

    private static Finding Outputs(SoundState state)
    {
        if (state.OutputsUnknown)
        {
            return new Finding(OutputsId, CheckState.CantTell, SoundText.OutputsTitle, SoundText.OutputsUnknown);
        }

        var active = state.Active.ToList();
        if (active.Count > 0)
        {
            return new Finding(OutputsId, CheckState.Fine, SoundText.OutputsTitle, SoundText.OutputsFine(active.Count));
        }

        if (Best(state.Outputs.Where(o => o.State == OutputState.SwitchedOff)) is { } off)
        {
            return new Finding(OutputsId, CheckState.Problem, SoundText.NoOutputTitle, SoundText.OutputOff(off.Name),
                new FixOffer(FixKind.SwitchOnOutput, off.Id, SoundText.OutputOffFix, SoundText.OutputOffWhatChanges(off.Name)));
        }

        return state.Outputs.Any(o => o.State == OutputState.Unplugged)
            ? new Finding(OutputsId, CheckState.Problem, SoundText.NoOutputTitle, SoundText.Unplugged, HandOff: SoundText.UnpluggedHandOff)
            : new Finding(OutputsId, CheckState.Problem, SoundText.NoOutputTitle, SoundText.NoOutput, HandOff: SoundText.NoOutputHandOff);
    }

    private static Finding Default(SoundState state)
    {
        var active = state.Active.ToList();
        if (state.Default is not { } current)
        {
            var best = Best(active)!;
            return new Finding(DefaultId, CheckState.Problem, SoundText.DefaultTitle, SoundText.NoDefault, Choose(best));
        }

        // Sound going to a monitor is the commonest reason for silence after plugging one in. It may be on purpose,
        // such as a TV, so it's only worth a look.
        if (current.Kind == OutputKind.Screen && Best(active.Where(o => o.Kind != OutputKind.Screen)) is { } other)
        {
            return new Finding(DefaultId, CheckState.WorthALook, SoundText.DefaultTitle, SoundText.GoingToScreen(current.Name, other.Name), Choose(other));
        }

        if (current.Kind is not (OutputKind.Bluetooth or OutputKind.Headphones or OutputKind.Headset) &&
            active.FirstOrDefault(o => o.Kind is OutputKind.Bluetooth or OutputKind.Headphones) is { } headphones)
        {
            return new Finding(DefaultId, CheckState.WorthALook, SoundText.DefaultTitle, SoundText.HeadphonesNotUsed(headphones.Name, current.Name), Choose(headphones));
        }

        return new Finding(DefaultId, CheckState.Fine, SoundText.DefaultTitle, SoundText.DefaultFine(current.Name));
    }

    private static FixOffer Choose(SoundOutput output) =>
        new(FixKind.ChooseOutput, output.Id, SoundText.ChooseFix(output.Name), SoundText.ChooseWhatChanges(output.Name));

    private static Finding Volume(SoundOutput output)
    {
        var turnUp = new FixOffer(FixKind.TurnUpOutput, output.Id, SoundText.TurnUpFix, SoundText.TurnUpWhatChanges(output.Name));
        return output switch
        {
            { Muted: true } => new Finding(VolumeId, CheckState.Problem, SoundText.VolumeTitle, SoundText.Muted(output.Name), turnUp),
            { Volume: < TooQuiet } => new Finding(VolumeId, CheckState.Problem, SoundText.VolumeTitle, SoundText.TooQuiet(output.Name, Percent(output.Volume.Value)), turnUp),
            { Volume: { } volume, Muted: false } => new Finding(VolumeId, CheckState.Fine, SoundText.VolumeTitle, SoundText.VolumeFine(Percent(volume))),
            _ => new Finding(VolumeId, CheckState.CantTell, SoundText.VolumeTitle, SoundText.VolumeUnknown),
        };
    }

    private static IEnumerable<Finding> Apps(SoundState state, SoundOutput output)
    {
        var quiet = state.Apps.Where(a => a.Muted || a.Volume < TooQuiet).DistinctBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ToList();
        if (quiet.Count == 0)
        {
            yield return new Finding(AppsId, CheckState.Fine, SoundText.AppsTitle, SoundText.AppsFine);
            yield break;
        }

        foreach (var app in quiet)
        {
            var fix = new FixOffer(FixKind.TurnUpApp, app.Session, SoundText.TurnUpFix, SoundText.AppWhatChanges(app.Name)) { Output = output.Id };
            yield return app.Muted
                ? new Finding($"{AppsId}:{app.Name}", CheckState.Problem, SoundText.AppMutedTitle(app.Name), SoundText.AppMuted(app.Name), fix)
                : new Finding($"{AppsId}:{app.Name}", CheckState.Problem, SoundText.AppQuietTitle(app.Name), SoundText.AppQuiet, fix);
        }
    }

    /// <summary>The output the person most likely wants: headphones they've connected, then speakers, then anything else.</summary>
    internal static SoundOutput? Best(IEnumerable<SoundOutput> outputs) =>
        outputs.OrderBy(o => o.Kind switch
        {
            OutputKind.Bluetooth => 0,
            OutputKind.Headphones => 1,
            OutputKind.Headset => 2,
            OutputKind.Speakers => 3,
            OutputKind.Digital => 4,
            OutputKind.Other => 5,
            _ => 6,
        }).FirstOrDefault();

    internal static int Percent(double volume) => (int)Math.Round(Math.Clamp(volume, 0, 1) * 100);
}
