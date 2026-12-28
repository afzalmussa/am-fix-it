using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Core.Platform;
using AMFixIt.Core.Sound;
using AMFixIt.Services;

namespace AMFixIt.ViewModels;

/// <summary>The extra buttons on the "No sound" screen.</summary>
public static class SoundActions
{
    public static IReadOnlyList<ProblemAction> Make(ITestSound tone, IDialogService dialogs, IShell shell, IAppLog log) =>
    [
        new(SoundText.TestSound, async () =>
        {
            await tone.PlayAsync();
            var heard = dialogs.Confirm(SoundText.HeardHeading, SoundText.HeardBody, SoundText.HeardYes, SoundText.HeardNo);
            log.Info($"The person {(heard ? "heard" : "didn't hear")} the test sound.");
            return heard ? SoundText.HeardIt : SoundText.NotHeard;
        }),
        new(SoundText.SoundSettings, () =>
        {
            shell.OpenSettings(SoundText.SoundSettingsAddress);
            return Task.FromResult<string?>(null);
        }, IsLink: true),
    ];
}
