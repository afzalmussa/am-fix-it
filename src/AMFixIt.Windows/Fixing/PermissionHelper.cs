using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Security.Principal;
using AMFixIt.Core.Configuration;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;

namespace AMFixIt.Windows.Fixing;

/// <summary>
/// Starts a second copy of AM Fix It with administrator rights just for one fix. Windows asks the person first. The
/// window itself never has those rights.
/// </summary>
public sealed class PermissionHelper(string program, IAppLog log) : IPermissionHelper
{
    // Windows' code for the person choosing No when asked for permission.
    private const int SaidNo = 1223;

    private static readonly TimeSpan TimeToConnect = TimeSpan.FromSeconds(60);

    public async Task<FixOutcome> RunAsync(PermissionRequest request, CancellationToken stop = default)
    {
        if (!PermissionRules.IsAllowed(request.Kind))
        {
            return FixOutcome.Failed;
        }

        var name = Guid.NewGuid().ToString("N");
        await using var pipe = new NamedPipeServerStream(FullName(name), PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        Process? helper;
        try
        {
            helper = await Task.Run(() => Process.Start(new ProcessStartInfo(program, [AppOptions.HelperFlag, name]) { UseShellExecute = true, Verb = "runas" }), CancellationToken.None).ConfigureAwait(false);
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == SaidNo)
        {
            log.Info("The person said no when Windows asked for permission.");
            return FixOutcome.PermissionRefused;
        }
        catch (Win32Exception ex)
        {
            log.Error("The part with permission couldn't start.", ex);
            return FixOutcome.PermissionRefused;
        }

        using (helper)
        using (var giveUp = CancellationTokenSource.CreateLinkedTokenSource(stop))
        {
            giveUp.CancelAfter(TimeToConnect);
            try
            {
                await pipe.WaitForConnectionAsync(giveUp.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is OperationCanceledException or IOException)
            {
                log.Error("The part with permission started but didn't get in touch.", ex);
                return FixOutcome.LostTouch;
            }

            return await WindowEnd.RunAsync(pipe, request, log).ConfigureAwait(false);
        }
    }

    /// <summary>What the second copy does: connects back to the window, does the one fix it's asked for and ends.</summary>
    public static async Task RunAsync(string name)
    {
        // The window can see who this is, but can't act with its permission.
        await using var pipe = new NamedPipeClientStream(".", FullName(name), PipeDirection.InOut, PipeOptions.Asynchronous, TokenImpersonationLevel.Identification);
        using var giveUp = new CancellationTokenSource(TimeToConnect);
        await pipe.ConnectAsync(giveUp.Token).ConfigureAwait(false);
        await HelperEnd.RunAsync(pipe, (end, request) => Task.Run(() => new FixesWithPermission(end).Run(request))).ConfigureAwait(false);
    }

    private static string FullName(string name) => "AMSoftware.FixIt." + name;
}
