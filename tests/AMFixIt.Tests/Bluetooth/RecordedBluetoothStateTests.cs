using AMFixIt.Core.Bluetooth;
using AMFixIt.Core.Support;
using AMFixIt.Tests.Support;

namespace AMFixIt.Tests.Bluetooth;

/// <summary>
/// Every file in tests/AMFixIt.Tests/States/bluetooth is what a real or made-up PC told the app, with what the app should
/// make of it. A support file sent in from a PC the app got wrong goes in that folder, with "found" corrected.
/// </summary>
public class RecordedBluetoothStateTests
{
    public static TheoryData<string> Files() => new(RepoFiles.Find(Path.Combine("tests", "AMFixIt.Tests", "States", "bluetooth"), "*.json").Select(RepoFiles.Relative));

    [Theory]
    [MemberData(nameof(Files))]
    public void The_app_finds_what_was_expected(string file)
    {
        var recorded = SupportFile.Read(RepoFiles.Read(file.Split('/')));

        Assert.NotNull(recorded?.Bluetooth);
        Assert.NotNull(recorded.Found);
        Assert.Equal(SupportFile.BluetoothProblem, recorded.Problem);
        var found = BluetoothChecker.Check(recorded.Bluetooth).Select(f => new SupportFinding(f.Id, f.State, f.Fix?.Kind)).ToList();
        Assert.Equal(recorded.Found, found);
    }

    [Fact]
    public void There_are_recorded_states_to_check()
    {
        Assert.True(Files().Count >= 10);
    }
}
