using AMFixIt.Core.Fixing;
using AMFixIt.Core.Printing;
using AMFixIt.Core.Sound;

namespace AMFixIt.Tests.Printing;

public class PrinterCheckerTests
{
    private static readonly Printer Pdf = new("Microsoft Print to PDF", "PORTPROMPT:", false);
    private static readonly Printer Usb = new("HP DeskJet", "USB001", false);
    private static readonly Printer Wifi = new("Canon TS5150", "network port", false) { HasNetworkAddress = true, Answers = true };

    private static Finding Find(PrinterState state, string id) => PrinterChecker.Check(state).Single(f => f.Id == id);

    [Fact]
    public void Print_to_pdf_as_the_default_offers_the_real_printer_by_name()
    {
        var finding = Find(new PrinterState([Pdf with { IsDefault = true }, Usb], ServiceState.Running), PrinterChecker.DefaultId);

        Assert.Equal(CheckState.WorthALook, finding.State);
        Assert.Contains("Microsoft Print to PDF", finding.Detail, StringComparison.Ordinal);
        Assert.Equal(FixKind.ChoosePrinter, finding.Fix?.Kind);
        Assert.Equal("HP DeskJet", finding.Fix?.Target);
        Assert.False(finding.Fix?.NeedsPermission);
    }

    [Fact]
    public void A_printer_with_documents_waiting_is_offered_first()
    {
        var finding = Find(new PrinterState([Pdf with { IsDefault = true }, Usb, Wifi with { Waiting = 2 }], ServiceState.Running), PrinterChecker.DefaultId);

        Assert.Equal("Canon TS5150", finding.Fix?.Target);
    }

    [Fact]
    public void A_cable_printer_is_offered_before_a_network_one()
    {
        var finding = Find(new PrinterState([Wifi, Usb], ServiceState.Running), PrinterChecker.DefaultId);

        Assert.Equal(CheckState.Problem, finding.State);
        Assert.Equal("HP DeskJet", finding.Fix?.Target);
    }

    [Fact]
    public void A_stopped_print_service_is_the_only_finding()
    {
        var found = PrinterChecker.Check(new PrinterState([], ServiceState.Stopped));

        var only = Assert.Single(found);
        Assert.Equal(FixKind.RestartPrintService, only.Fix?.Kind);
        Assert.True(only.Fix?.NeedsPermission);
    }

    [Fact]
    public void Fixes_that_change_a_printer_for_everyone_need_permission()
    {
        var found = PrinterChecker.Check(new PrinterState([Usb with { IsDefault = true, Paused = true, Offline = true, Stuck = 1, Waiting = 1 }], ServiceState.Running));

        Assert.All(found.Where(f => f.Fix is not null), f => Assert.True(f.Fix!.NeedsPermission));
        Assert.Equal(
            [FixKind.ResumePrinter, FixKind.UsePrinterOnline, FixKind.ClearPrintQueue],
            found.Select(f => f.Fix?.Kind).OfType<FixKind>());
        Assert.Equal("HP DeskJet", found.Single(f => f.Id == PrinterChecker.PausedId).Fix?.Target);
    }

    [Fact]
    public void Clearing_the_queue_says_documents_will_need_printing_again()
    {
        var fix = Find(new PrinterState([Usb with { IsDefault = true, Stuck = 1, Waiting = 1 }], ServiceState.Running), PrinterChecker.StuckId).Fix;

        Assert.Contains("print them again", fix?.WhatChanges, StringComparison.Ordinal);
        Assert.Contains("every printer", fix?.WhatChanges, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(PrinterError.NoPaper, CheckState.Problem)]
    [InlineData(PrinterError.LowPaper, CheckState.WorthALook)]
    [InlineData(PrinterError.Jammed, CheckState.Problem)]
    [InlineData(PrinterError.LowInk, CheckState.WorthALook)]
    public void Printer_errors_hand_over_with_what_to_do(PrinterError error, CheckState expected)
    {
        var finding = Find(new PrinterState([Usb with { IsDefault = true, Error = error }], ServiceState.Running), PrinterChecker.ErrorId);

        Assert.Equal(expected, finding.State);
        Assert.Null(finding.Fix);
        Assert.False(string.IsNullOrWhiteSpace(finding.HandOff));
    }

    [Fact]
    public void A_printer_that_does_not_answer_hands_over()
    {
        var finding = Find(new PrinterState([Wifi with { IsDefault = true, Answers = false }], ServiceState.Running), PrinterChecker.NetworkId);

        Assert.Equal(CheckState.Problem, finding.State);
        Assert.NotNull(finding.HandOff);
    }

    [Fact]
    public void Only_the_printer_documents_go_to_is_looked_at()
    {
        var found = PrinterChecker.Check(new PrinterState([Usb with { IsDefault = true }, Wifi with { Paused = true }], ServiceState.Running));

        Assert.DoesNotContain(found, f => f.Id == PrinterChecker.PausedId);
    }

    [Theory]
    [InlineData("Microsoft Print to PDF", "PORTPROMPT:", PrinterConnection.None)]
    [InlineData("Fax", "SHRFAX:", PrinterConnection.None)]
    [InlineData("OneNote (Desktop)", "nul:", PrinterConnection.None)]
    [InlineData("HP", "USB001", PrinterConnection.Cable)]
    [InlineData("Brother", "WSD-1234", PrinterConnection.FoundByWindows)]
    [InlineData(@"\\OFFICE\HP", "network port", PrinterConnection.Shared)]
    public void Connections_are_told_apart(string name, string port, PrinterConnection expected)
    {
        Assert.Equal(expected, new Printer(name, port, false).Connection);
    }

    [Theory]
    [InlineData(0x2, 1, true)]
    [InlineData(0x200, 1, true)]
    [InlineData(0x8, 1, false)]
    [InlineData(0x8, 11, true)]
    [InlineData(0x10, 30, false)]
    [InlineData(0x6, 30, false)]
    public void Documents_count_as_stuck_when_they_have_gone_wrong_or_waited_too_long(long status, int minutes, bool expected)
    {
        Assert.Equal(expected, PrinterKinds.IsStuck(status, TimeSpan.FromMinutes(minutes)));
    }

    [Theory]
    [InlineData(2, PrinterError.None)]
    [InlineData(9, PrinterError.None)]
    [InlineData(4, PrinterError.NoPaper)]
    [InlineData(7, PrinterError.DoorOpen)]
    [InlineData(8, PrinterError.Jammed)]
    [InlineData(1, PrinterError.Other)]
    public void Windows_error_numbers_are_read(long detected, PrinterError expected)
    {
        Assert.Equal(expected, PrinterKinds.ErrorOf(detected));
    }
}
