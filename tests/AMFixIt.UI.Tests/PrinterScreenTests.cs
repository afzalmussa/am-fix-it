using AMFixIt.Core.Fixing;
using AMFixIt.Core.Printing;
using AMFixIt.Core.Sound;

namespace AMFixIt.UI.Tests;

public class PrinterScreenTests
{
    [Fact]
    public async Task Print_to_pdf_is_found_switched_away_from_and_undone()
    {
        var (screen, printers, last, _) = Screens.Printer(FakePrinterSystem.PdfChosen());
        await screen.LoadAsync();

        Assert.Equal(PrinterText.Heading, screen.Heading);
        await screen.Findings.Single(f => f.Finding.Id == PrinterChecker.DefaultId).FixCommand.ExecuteAsync(null);

        Assert.Equal(["choose HP DeskJet"], printers.Calls);
        Assert.StartsWith("Fixed: Where documents go.", screen.NewsText);
        Assert.Equal("Documents were moved from Microsoft Print to PDF to HP DeskJet.", last.Read()?.Description);

        await screen.UndoCommand.ExecuteAsync(null);

        Assert.Equal("choose Microsoft Print to PDF", printers.Calls[^1]);
        Assert.Equal(FixText.Undone, screen.NewsText);
    }

    [Fact]
    public async Task A_paused_printer_is_resumed_with_permission_and_checked_again()
    {
        FakePrinterSystem? printers = null;
        var paused = new PrinterState([new Printer("HP DeskJet", "USB001", true) { Paused = true }], ServiceState.Running);
        var permission = new FakePermission(FixOutcome.Done, () => printers!.State = printers.State with
        {
            Printers = printers.State.Printers.Select(p => p with { Paused = false }).ToList(),
        });
        (var screen, printers, _, _) = Screens.Printer(paused, permission);
        await screen.LoadAsync();

        await screen.Findings.Single(f => f.Finding.Id == PrinterChecker.PausedId).FixCommand.ExecuteAsync(null);

        Assert.Equal([new PermissionRequest(FixKind.ResumePrinter, "HP DeskJet")], permission.Asked);
        Assert.StartsWith("Fixed: Printing on HP DeskJet.", screen.NewsText);
        Assert.False(screen.CanUndo);
    }

    [Fact]
    public async Task The_test_page_goes_to_the_printer_that_was_checked()
    {
        var (screen, printers, _, _) = Screens.Printer(FakePrinterSystem.PdfChosen());
        await screen.LoadAsync();

        await screen.Actions.Single(a => a.Text == PrinterText.TestPage).Run.ExecuteAsync(null);

        Assert.Equal(["test page HP DeskJet"], printers.Calls);
        Assert.Equal(PrinterText.TestPageSent("HP DeskJet"), screen.AfterText);
    }

    [Fact]
    public async Task With_no_real_printer_the_test_page_says_so()
    {
        var (screen, printers, _, _) = Screens.Printer(new PrinterState([new Printer("Microsoft Print to PDF", "PORTPROMPT:", true)], ServiceState.Running));
        await screen.LoadAsync();

        await screen.Actions.Single(a => a.Text == PrinterText.TestPage).Run.ExecuteAsync(null);

        Assert.Empty(printers.Calls);
        Assert.Equal(PrinterText.NoPrinterForTest, screen.AfterText);
    }
}
