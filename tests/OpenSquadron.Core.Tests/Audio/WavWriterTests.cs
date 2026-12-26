using OpenSquadron.Core.Audio;

namespace OpenSquadron.Core.Tests.Audio;

/// <summary>
/// WAV files byte for byte.
/// </summary>
public class WavWriterTests
{
    [Fact]
    public void Stereo_file_has_header_and_values()
    {
        byte[] file = WavWriter.Write([1, -2], 2, 22050);

        Assert.Equal(
            Convert.FromHexString(
                "52494646" + "28000000" + "57415645" + // RIFF, 40 bytes, WAVE
                "666D7420" + "10000000" + "0100" + "0200" + "22560000" + "88580100" + "0400" + "1000" +
                "64617461" + "04000000" + "0100" + "FEFF"),
            file);
    }

    [Fact]
    public void Loop_is_written_with_its_last_frame()
    {
        byte[] file = WavWriter.Write(new short[10], 1, 8000, new WavSampler(60, 2, 5));

        Assert.Equal(file.Length - 8, BitConverter.ToInt32(file, 4));
        Assert.Equal(
            Convert.FromHexString(
                "736D706C" + "3C000000" + "00000000" + "00000000" + "48E80100" + "3C000000" + "00000000" +
                "00000000" + "00000000" + "01000000" + "00000000" + // 125000 ns, key 60, 1 loop
                "00000000" + "00000000" + "02000000" + "06000000" + "00000000" + "00000000"),
            file[(44 + 20)..]);
    }

    [Fact]
    public void Root_key_is_written_without_a_loop()
    {
        byte[] file = WavWriter.Write(new short[1], 1, 8000, new WavSampler(72, 0, 0));

        Assert.Equal(44 + 2 + 8 + 36, file.Length);
        Assert.Equal(file.Length - 8, BitConverter.ToInt32(file, 4));
        Assert.Equal(36, BitConverter.ToInt32(file, 46 + 4));
        Assert.Equal(72, BitConverter.ToInt32(file, 46 + 8 + 12));
        Assert.Equal(0, BitConverter.ToInt32(file, 46 + 8 + 28));
    }

    [Fact]
    public void Half_a_frame_is_rejected() =>
        Assert.Throws<ArgumentException>(() => WavWriter.Write(new short[3], 2, 22050));
}
