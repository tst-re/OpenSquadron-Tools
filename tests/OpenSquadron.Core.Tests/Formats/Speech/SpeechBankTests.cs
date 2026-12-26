using System.Buffers.Binary;
using OpenSquadron.Core.Formats.Speech;
using OpenSquadron.Core.Tests.Audio;

namespace OpenSquadron.Core.Tests.Formats.Speech;

/// <summary>
/// The entry table and stream headers of the speech bank, valid and damaged.
/// </summary>
public class SpeechBankTests
{
    [Fact]
    public void Recordings_are_read_with_rate_and_length()
    {
        List<SpeechRecording> recordings = SpeechBank.Read(SoundSample.Speech());

        Assert.Equal([new SpeechRecording(0, 8000, 20), new SpeechRecording(1, 16000, 40)], recordings);
        Assert.Equal(0.4, recordings[0].Seconds);
        Assert.Equal(0.4, recordings[1].Seconds);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(11)]
    [InlineData(23)]
    public void Truncated_bank_is_rejected(int length) => Assert.Throws<InvalidDataException>(
        () => SpeechBank.Read(SoundSample.Speech().AsSpan(0, length)));

    [Theory]
    [InlineData(0, 0xFFFFFFFF)] // count
    [InlineData(0, 0x40000000)]
    [InlineData(4, 0x00FFFFFF)] // offset of stream 0
    [InlineData(16, 0)] // its number of frames
    public void Damaged_value_is_rejected(int offset, uint value)
    {
        byte[] bank = SoundSample.Speech();
        BinaryPrimitives.WriteUInt32BigEndian(bank.AsSpan(offset), value);

        Assert.Throws<InvalidDataException>(() => SpeechBank.Read(bank));
    }

    [Fact]
    public void Bank_without_recordings_is_empty() => Assert.Empty(SpeechBank.Read(new byte[4]));
}
