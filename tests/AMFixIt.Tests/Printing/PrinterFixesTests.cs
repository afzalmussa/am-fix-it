using AMFixIt.Core.Fixing;
using AMFixIt.Core.Printing;
using AMFixIt.Core.Sound;
using AMFixIt.Tests.Sound;
using AMFixIt.Tests.Support;
using Microsoft.Extensions.Time.Testing;

namespace AMFixIt.Tests.Printing;

internal sealed class FakePrinters(PrinterState state) : IPrinterSystem
{
    public PrinterState State { get; set; } = state;

    public List<string> Calls { get; } = [];

    public bool Works { get; set; } = true;

    public Task<PrinterState> ReadAsync(CancellationToken stop = default) => Task.FromResult(State);

    public bool ChoosePrinter(string name) => Did($"choose {name}");

    public bool PrintTestPage(string name) => Did($"test page {name}");

    private bool Did(string call)
    {
        Calls.Add(call);
        return Works;
    }
}

public class PrinterFixesTests
{
    private static readonly FakeTimeProvider Clock = new(new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero));

    private static PrinterState Before() => new(
        [new Printer("Microsoft Print to PDF", "PORTPROMPT:", true), new Printer("HP DeskJet", "USB001", false) { Paused = true }],
        ServiceState.Running);

    private static (PrinterFixes Fixes, FakePrinters Printers, FakePermission Permission) Make(bool dryRun = false, FixOutcome permission = FixOutcome.Done)
    {
        var printers = new FakePrinters(Before());
        var helper = new FakePermission(permission);
        return (new PrinterFixes(printers, helper, new MemoryLog(), Clock, dryRun), printers, helper);
    }

    [Fact]
    public async Task Choosing_a_printer_can_be_undone()
    {
        var (fixes, printers, _) = Make();

        var result = await fixes.ApplyAsync(new FixOffer(FixKind.ChoosePrinter, "HP DeskJet", "Use HP DeskJet", ""), Before());

        Assert.Equal(FixOutcome.Done, result.Outcome);
        Assert.Equal(["choose HP DeskJet"], printers.Calls);
        Assert.Equal("Microsoft Print to PDF", result.Undo?.PreviousPrinter);
        Assert.Equal("Documents were moved from Microsoft Print to PDF to HP DeskJet.", result.Undo?.Description);

        Assert.True(await fixes.UndoAsync(result.Undo!));
        Assert.Equal("choose Microsoft Print to PDF", printers.Calls[^1]);
    }

    [Fact]
    public async Task Choosing_when_windows_refuses_fails_with_nothing_to_undo()
    {
        var (fixes, printers, _) = Make();
        printers.Works = false;

        var result = await fixes.ApplyAsync(new FixOffer(FixKind.ChoosePrinter, "HP DeskJet", "", ""), Before());

        Assert.Equal(FixOutcome.Failed, result.Outcome);
        Assert.Null(result.Undo);
    }

    [Theory]
    [InlineData(FixKind.ResumePrinter, "HP DeskJet")]
    [InlineData(FixKind.UsePrinterOnline, "HP DeskJet")]
    [InlineData(FixKind.ClearPrintQueue, null)]
    [InlineData(FixKind.RestartPrintService, null)]
    public async Task Fixes_with_permission_go_to_the_helper_and_cannot_be_undone(FixKind kind, string? target)
    {
        var (fixes, printers, helper) = Make();

        var result = await fixes.ApplyAsync(new FixOffer(kind, target, "", "", NeedsPermission: true), Before());

        Assert.Equal(FixOutcome.Done, result.Outcome);
        Assert.Null(result.Undo);
        Assert.Equal(new PermissionRequest(kind, target), helper.Asked.Single());
        Assert.Empty(printers.Calls);
        Assert.True(PermissionRules.IsAllowed(kind));
    }

    [Fact]
    public async Task Saying_no_to_permission_is_passed_on()
    {
        var (fixes, _, _) = Make(permission: FixOutcome.PermissionRefused);

        var result = await fixes.ApplyAsync(new FixOffer(FixKind.ResumePrinter, "HP DeskJet", "", "", NeedsPermission: true), Before());

        Assert.Equal(FixOutcome.PermissionRefused, result.Outcome);
    }

    [Fact]
    public async Task Test_mode_changes_nothing()
    {
        var (fixes, printers, helper) = Make(dryRun: true);

        var result = await fixes.ApplyAsync(new FixOffer(FixKind.ClearPrintQueue, null, "", "", NeedsPermission: true), Before());

        Assert.Equal(FixOutcome.DryRun, result.Outcome);
        Assert.Empty(printers.Calls);
        Assert.Empty(helper.Asked);
    }

    [Fact]
    public async Task The_problem_only_owns_its_own_undo_and_saves_a_support_file()
    {
        var printers = new FakePrinters(Before());
        var problem = new PrinterProblem(printers, new PrinterFixes(printers, new FakePermission(), new MemoryLog(), Clock), new MemoryLog());

        Assert.Null(problem.SupportDetails("0.2.0", "Windows 11", Clock.GetUtcNow()));
        var found = await problem.CheckAsync();

        Assert.Contains(found, f => f.Fix?.Kind == FixKind.ChoosePrinter);
        Assert.Equal("HP DeskJet", problem.TestPrinter);
        Assert.True(problem.Owns(new UndoStep(FixKind.ChoosePrinter, "x", "", Clock.GetUtcNow())));
        Assert.False(problem.Owns(new UndoStep(FixKind.ChooseOutput, "x", "", Clock.GetUtcNow())));
        Assert.Contains("\"problem\": \"printer\"", problem.SupportDetails("0.2.0", "Windows 11", Clock.GetUtcNow()), StringComparison.Ordinal);
    }
}
