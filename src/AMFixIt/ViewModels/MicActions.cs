using AMFixIt.Core.Fixing;
using AMFixIt.Core.Microphone;
using AMFixIt.Core.Platform;
using AMFixIt.Core.Sound;

namespace AMFixIt.ViewModels;

/// <summary>The extra buttons on the "Microphone not working" screen.</summary>
public static class MicActions
{
    public static IReadOnlyList<ProblemAction> Make(IShell shell) =>
    [
        new(MicText.SoundSettings, () =>
        {
            shell.OpenSettings(SoundText.SoundSettingsAddress);
            return Task.FromResult<string?>(null);
        }),
        new(MicText.PrivacySettings, () =>
        {
            shell.OpenSettings(MicText.PrivacySettingsAddress);
            return Task.FromResult<string?>(null);
        }, IsLink: true),
    ];
}
