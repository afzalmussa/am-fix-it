using System.IO.Pipes;
using AMFixIt.Core.Fixing;
using AMFixIt.Core.Logging;
using AMFixIt.Tests.Support;

namespace AMFixIt.Tests.Fixing;

/// <summary>The two copies of the app talking over a pipe, the way they do on Windows, without the permission part.</summary>
public class HelperLinkTests
{
    private static async Task<(FixOutcome Outcome, List<PermissionRequest> Done, MemoryLog Log)> RunAsync(PermissionRequest wanted, Func<HelperEnd, PermissionRequest, Task<FixOutcome>>? fix = null)
    {
        var name = "amfixit-test-" + Guid.NewGuid().ToString("N");
        var done = new List<PermissionRequest>();
        await using var server = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        await using var client = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
        var connecting = server.WaitForConnectionAsync();
        await client.ConnectAsync();
        await connecting;

        var helper = HelperEnd.RunAsync(client, fix ?? ((end, request) =>
        {
            done.Add(request);
            end.Info("Restarted the sound services.");
            return Task.FromResult(FixOutcome.Done);
        }));
        var log = new MemoryLog();
        var outcome = await WindowEnd.RunAsync(server, wanted, log);
        server.Disconnect();
        await helper;
        return (outcome, done, log);
    }

    [Fact]
    public async Task The_helper_does_the_fix_and_its_log_reaches_the_window()
    {
        var (outcome, done, log) = await RunAsync(new PermissionRequest(FixKind.RestartSoundService, null));

        Assert.Equal(FixOutcome.Done, outcome);
        Assert.Equal([new PermissionRequest(FixKind.RestartSoundService, null)], done);
        Assert.True(log.Has(LogLevel.Info, "With permission: Restarted the sound services."));
    }

    [Fact]
    public async Task The_helper_refuses_anything_that_does_not_need_permission()
    {
        var (outcome, done, log) = await RunAsync(new PermissionRequest(FixKind.ChooseOutput, "spk"));

        Assert.Equal(FixOutcome.Failed, outcome);
        Assert.Empty(done);
        Assert.True(log.Has(LogLevel.Error, "Refused ChooseOutput"));
    }

    [Fact]
    public async Task A_fix_that_throws_is_reported_as_failed()
    {
        var (outcome, _, log) = await RunAsync(new PermissionRequest(FixKind.SwitchOnDevice, "x"), (_, _) => throw new InvalidOperationException("no"));

        Assert.Equal(FixOutcome.Failed, outcome);
        Assert.True(log.Has(LogLevel.Error, "SwitchOnDevice didn't finish"));
    }

    [Fact]
    public async Task The_window_hears_when_the_helper_goes_quiet()
    {
        var name = "amfixit-test-" + Guid.NewGuid().ToString("N");
        await using var server = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        await using (var client = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous))
        {
            var connecting = server.WaitForConnectionAsync();
            await client.ConnectAsync();
            await connecting;
        }

        Assert.Equal(FixOutcome.LostTouch, await WindowEnd.RunAsync(server, new PermissionRequest(FixKind.RestartSoundService, null), new MemoryLog()));
    }

    [Fact]
    public void Only_the_listed_fixes_can_be_done_with_permission()
    {
        var allowed = Enum.GetValues<FixKind>().Where(PermissionRules.IsAllowed);

        Assert.Equal([FixKind.SwitchOnDevice, FixKind.RestartSoundService, FixKind.ResumePrinter, FixKind.UsePrinterOnline, FixKind.ClearPrintQueue, FixKind.RestartPrintService, FixKind.RestartWifiService, FixKind.RenewAddress, FixKind.AllowCameraForPc, FixKind.AllowMicrophoneForPc, FixKind.RestartBluetoothService], allowed);
    }
}
