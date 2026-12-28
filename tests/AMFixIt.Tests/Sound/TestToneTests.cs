using System.Text;
using AMFixIt.Core.Sound;

namespace AMFixIt.Tests.Sound;

public class TestToneTests
{
    [Fact]
    public void The_test_sound_is_a_proper_WAV_file_about_a_second_long()
    {
        var wav = TestTone.Make();

        Assert.Equal("RIFF", Encoding.ASCII.GetString(wav, 0, 4));
        Assert.Equal("WAVE", Encoding.ASCII.GetString(wav, 8, 4));
        Assert.Equal(wav.Length - 8, BitConverter.ToInt32(wav, 4));
        var seconds = BitConverter.ToInt32(wav, 40) / 2.0 / TestTone.SampleRate;
        Assert.InRange(seconds, 0.9, 1.2);
    }

    [Fact]
    public void It_starts_and_ends_silently_so_there_is_no_click()
    {
        var wav = TestTone.Make();

        Assert.Equal(0, BitConverter.ToInt16(wav, 44));
        Assert.InRange(BitConverter.ToInt16(wav, wav.Length - 2), (short)-200, (short)200);
    }
}
