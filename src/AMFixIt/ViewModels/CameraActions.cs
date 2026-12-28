using AMFixIt.Core.Camera;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Platform;

namespace AMFixIt.ViewModels;

/// <summary>The extra buttons on the "Camera not working" screen.</summary>
public static class CameraActions
{
    public static IReadOnlyList<ProblemAction> Make(IShell shell) =>
    [
        new(CameraText.OpenCamera, () =>
        {
            shell.OpenSettings(CameraText.CameraAppAddress);
            return Task.FromResult<string?>(null);
        }),
        new(CameraText.PrivacySettings, () =>
        {
            shell.OpenSettings(CameraText.PrivacySettingsAddress);
            return Task.FromResult<string?>(null);
        }, IsLink: true),
    ];
}
