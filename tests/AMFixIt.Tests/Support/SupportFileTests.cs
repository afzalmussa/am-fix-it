using AMFixIt.Core.Printing;
using AMFixIt.Core.Sound;
using AMFixIt.Core.Support;

namespace AMFixIt.Tests.Support;

public class SupportFileTests
{
    private static readonly DateTimeOffset Saved = new(2026, 12, 28, 11, 30, 0, TimeSpan.Zero);

    private static SoundState State() => new(
        [
            new SoundOutput("spk", "Speakers", OutputKind.Speakers, OutputState.Active, true) { Volume = 0.5, Muted = false },
            new SoundOutput("bt", "Afzal's AirPods", OutputKind.Bluetooth, OutputState.Active, false) { Volume = 0.5, Muted = false },
            new SoundOutput("bt2", "Afzal's AirPods Hands-Free", OutputKind.Bluetooth, OutputState.Active, false),
        ],
        [new SoundCard("BTHENUM\\x", "Afzal's AirPods Hands-Free AG Audio", 0)],
        [new AppSound("s1", "Spotify", 1, false)],
        ServiceState.Running);

    [Fact]
    public void Bluetooth_names_are_replaced_everywhere_they_appear()
    {
        var json = SupportFile.ForSound(State(), "0.1.0", "Windows 11", Saved).Write();

        Assert.DoesNotContain("Afzal", json);
        Assert.Contains("Bluetooth device 1", json);
        Assert.Contains("Bluetooth device 2", json);
        Assert.Contains("Speakers", json);
    }

    [Fact]
    public void A_saved_file_reads_back_as_the_same_state_and_what_the_app_found()
    {
        var file = SupportFile.ForSound(State(), "0.1.0", "Windows 11", Saved);

        var read = SupportFile.Read(file.Write());

        Assert.NotNull(read?.Sound);
        Assert.Equal(file.Sound!.Outputs, read.Sound.Outputs);
        Assert.Equal(file.Found, read.Found);
        Assert.Equal("sound", read.Problem);
    }

    [Fact]
    public void A_file_that_is_not_a_support_file_reads_as_nothing()
    {
        Assert.Null(SupportFile.Read("{ broken"));
    }

    [Fact]
    public void The_file_name_says_what_it_is_and_when()
    {
        Assert.Equal("AM Fix It sound details 2026-12-28 1130.json", SupportFile.FileName("sound", Saved));
    }

    [Fact]
    public void Shared_printers_lose_the_name_of_the_pc_they_are_on_and_network_ports_lose_their_address()
    {
        var state = new PrinterState(
            [
                new Printer(@"\\SAMS-LAPTOP\HP LaserJet", "SAMS-LAPTOP", true),
                new Printer(@"\\sams-laptop\Canon", "SAMS-LAPTOP", false),
                new Printer(@"\\STUDY\Epson", "STUDY", false),
                new Printer("Brother", "192.168.1.40", false) { HasNetworkAddress = true },
                new Printer("HP DeskJet", "USB001", false),
            ],
            ServiceState.Running);

        var file = SupportFile.ForPrinter(state, "0.2.0", "Windows 11", Saved);
        var json = file.Write();

        Assert.DoesNotContain("SAMS", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("STUDY", json, StringComparison.Ordinal);
        Assert.DoesNotContain("192.168", json, StringComparison.Ordinal);
        Assert.Equal([@"\\PC 1\HP LaserJet", @"\\PC 1\Canon", @"\\PC 2\Epson", "Brother", "HP DeskJet"], file.Printer!.Printers.Select(p => p.Name));
        Assert.Equal("USB001", file.Printer.Printers[^1].Port);
        Assert.Equal(file.Printer.Printers, SupportFile.Read(json)?.Printer?.Printers);
    }
}
