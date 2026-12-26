using System.Buffers.Binary;
using OpenSquadron.Core.Binary;

namespace OpenSquadron.Core.Formats.Snd;

/// <summary>
/// The samples of the audio groups: the directory <c>sdir_SND</c> with the data <c>samp_SND</c>.
/// </summary>
/// <remarks>
/// <see cref="Read"/> applies the rules of the engine's check <c>snd_CheckSamples</c>
/// (<c>src/libs/engine/audio/snd/include/snd/snd_check.h</c>) and two of its own: the format must be 16-bit PCM and
/// the rate at least 1.
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/snd.md#sample-directory-sdir_snd">SND
/// format</seealso>
public sealed class SndSampleBank
{
    private const string DirectoryName = "sdir_SND";
    private const string DataName = "samp_SND";
    private const int ListEnd = 0xFFFF;
    private const int MinLoop = 4;

    /// <summary>
    /// Values the mixer reads behind a sample, and behind a loop that ends with the sample.
    /// </summary>
    private const int ValuesAfterEnd = 11;
    private const int ValuesAfterLoop = 3;

    /// <summary>
    /// Bytes a program adds behind <c>samp_SND</c>, so the last sample may lack them (<c>SND_SAMPLE_PADDING</c>).
    /// </summary>
    private const int Padding = 22;

    private readonly byte[] data;

    private SndSampleBank(List<SndSample> samples, byte[] data)
    {
        Samples = samples;
        this.data = data;
    }

    /// <summary>
    /// Gets the samples, in stored order.
    /// </summary>
    public IReadOnlyList<SndSample> Samples { get; }

    /// <summary>
    /// Reads the sample directory and checks it against the sample data.
    /// </summary>
    /// <param name="directory">Content of <c>sdir_SND</c>.</param>
    /// <param name="data">Content of <c>samp_SND</c>; the bank keeps it.</param>
    /// <returns>The samples.</returns>
    /// <exception cref="InvalidDataException">The directory is damaged or does not fit the data.</exception>
    public static SndSampleBank Read(ReadOnlySpan<byte> directory, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var samples = new List<SndSample>();
        var reader = new SpanReader(directory, DirectoryName);
        while (true)
        {
            int id = reader.ReadUInt16LittleEndian("sample id");
            if (id == ListEnd)
            {
                return new SndSampleBank(samples, data);
            }

            reader.ReadUInt16LittleEndian("reserved_02");
            uint dataOffset = (uint)reader.ReadInt32LittleEndian("dataOffset");
            uint rateAndKey = (uint)reader.ReadInt32LittleEndian("rateAndRootKey");
            uint countAndFormat = (uint)reader.ReadInt32LittleEndian("endSampleAndFmt");
            uint loopStart = (uint)reader.ReadInt32LittleEndian("loopStartSample");
            uint loopLength = (uint)reader.ReadInt32LittleEndian("loopLength");
            int count = (int)(countAndFormat & 0xFFFFFF);
            int rate = (int)(rateAndKey & 0xFFFFFF);
            if (countAndFormat >> 24 != 0)
            {
                throw Damaged(id, $"unknown format {countAndFormat >> 24}");
            }

            if (rate == 0)
            {
                throw Damaged(id, "sample rate 0");
            }

            if (count == 0)
            {
                throw Damaged(id, "sample without values");
            }

            int valuesAfter = ValuesAfterEnd;
            if (loopLength != 0)
            {
                long loopEnd = (long)loopStart + loopLength;
                if (loopLength < MinLoop)
                {
                    throw Damaged(id, $"loop shorter than {MinLoop} values");
                }

                if (loopEnd > count)
                {
                    throw Damaged(id, "loop behind the end of the sample");
                }

                if (loopEnd == count)
                {
                    valuesAfter = ValuesAfterLoop;
                }
            }

            // The values themselves must be in the file; only those after them may be in the padding.
            long end = dataOffset + (2L * count);
            if (end > data.Length || end + (2L * valuesAfter) > data.Length + (long)Padding)
            {
                throw Damaged(id, $"sample outside {DataName} ({data.Length} bytes)");
            }

            samples.Add(new SndSample(
                id, dataOffset, rate, (int)(rateAndKey >> 24), count,
                loopLength == 0 ? 0 : (int)loopStart, (int)loopLength));
        }
    }

    /// <summary>
    /// Gets the values of a sample.
    /// </summary>
    /// <param name="sample">A sample of this bank.</param>
    /// <returns>A new array with <see cref="SndSample.ValueCount"/> values, mono.</returns>
    public short[] GetValues(SndSample sample)
    {
        ArgumentNullException.ThrowIfNull(sample);
        ReadOnlySpan<byte> bytes = data.AsSpan((int)sample.DataOffset, 2 * sample.ValueCount);
        var values = new short[sample.ValueCount];
        for (int i = 0; i < values.Length; ++i)
        {
            values[i] = BinaryPrimitives.ReadInt16LittleEndian(bytes[(2 * i)..]);
        }

        return values;
    }

    private static InvalidDataException Damaged(int id, string problem) =>
        new($"{DirectoryName}: sample {id}: {problem}.");
}
