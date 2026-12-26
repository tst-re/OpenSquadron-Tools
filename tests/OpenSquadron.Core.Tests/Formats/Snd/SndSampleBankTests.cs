using OpenSquadron.Core.Formats.Snd;
using OpenSquadron.Core.Tests.Audio;

namespace OpenSquadron.Core.Tests.Formats.Snd;

/// <summary>
/// The sample directory, valid and damaged. The rules it shares with the engine are also in
/// <see cref="AudioEngineTests"/>, compared with the engine's check.
/// </summary>
public class SndSampleBankTests
{
    [Fact]
    public void Sample_is_read_with_its_values()
    {
        SndSampleBank bank = SndSampleBank.Read(SoundSample.Directory(2, 16000, 72, 90, 10, 20), SoundSample.Data());

        SndSample sample = Assert.Single(bank.Samples);
        Assert.Equal(new SndSample(1, 2, 16000, 72, 90, 10, 20), sample);
        Assert.True(sample.HasLoop);
        Assert.Equal(90 / 16000.0, sample.Seconds);
        Assert.Equal(Enumerable.Range(1, 90).Select(SoundSample.Value), bank.GetValues(sample));
    }

    [Fact]
    public void Loop_start_without_a_loop_is_ignored()
    {
        SndSampleBank bank = SndSampleBank.Read(SoundSample.Directory(0, 22050, 60, 50, 0x11, 0), SoundSample.Data());

        Assert.False(bank.Samples[0].HasLoop);
        Assert.Equal(0, bank.Samples[0].LoopStart);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(23)]
    [InlineData(24)]
    [InlineData(25)]
    public void Truncated_directory_is_rejected(int length) => Assert.Throws<InvalidDataException>(
        () => SndSampleBank.Read(SoundSample.Directory().AsSpan(0, length), SoundSample.Data()));

    [Theory]
    [InlineData(0, 100, "sample rate 0")]
    [InlineData(22050, 0x01000064, "unknown format 1")]
    [InlineData(22050, 0xFFFFFF, "outside samp_SND")]
    public void Damaged_record_is_rejected_with_its_id(uint rate, uint countAndFormat, string problem)
    {
        InvalidDataException e = Assert.Throws<InvalidDataException>(() => SndSampleBank.Read(
            SoundSample.Directory(0, rate, 60, countAndFormat, 0, 0), SoundSample.Data()));

        Assert.StartsWith("sdir_SND: sample 1: ", e.Message, StringComparison.Ordinal);
        Assert.Contains(problem, e.Message, StringComparison.Ordinal);
    }
}
