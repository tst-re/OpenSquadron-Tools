using OpenSquadron.Core.Binary;

namespace OpenSquadron.Core.Audio;

/// <summary>
/// Writes WAV files: 16-bit PCM, with an optional <c>smpl</c> chunk for the root key and a loop.
/// </summary>
public static class WavWriter
{
    private const int ChunkHeaderSize = 8;
    private const int FormatChunkSize = 16;
    private const int SamplerChunkSize = 36;
    private const int LoopSize = 24;
    private const int BytesPerValue = 2;
    private const ushort FormatPcm = 1;

    /// <summary>
    /// Encodes a sound as a WAV file.
    /// </summary>
    /// <param name="values">The values; with several channels one of each in turn, left first.</param>
    /// <param name="channels">Number of channels, at least 1.</param>
    /// <param name="sampleRate">Frames per second, at least 1.</param>
    /// <param name="sampler">Root key and loop, or <see langword="null"/> for a file without a <c>smpl</c>
    /// chunk.</param>
    /// <returns>The bytes of the file.</returns>
    /// <exception cref="ArgumentException"><paramref name="values"/> does not hold whole frames.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="channels"/> or <paramref name="sampleRate"/> is
    /// less than 1.</exception>
    public static byte[] Write(ReadOnlySpan<short> values, int channels, int sampleRate, WavSampler? sampler = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(channels, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(sampleRate, 1);
        if (values.Length % channels != 0)
        {
            throw new ArgumentException("The values do not make whole frames.", nameof(values));
        }

        int dataSize = checked(values.Length * BytesPerValue);
        int samplerSize = sampler is null ? 0 : SamplerChunkSize + (sampler.LoopLength > 0 ? LoopSize : 0);
        int size = checked(4 + ChunkHeaderSize + FormatChunkSize + ChunkHeaderSize + dataSize +
            (sampler is null ? 0 : ChunkHeaderSize + samplerSize));
        var file = new byte[ChunkHeaderSize + size];
        var writer = new SpanWriter(file);
        writer.WriteBytes("RIFF"u8);
        writer.WriteInt32LittleEndian(size);
        writer.WriteBytes("WAVE"u8);

        writer.WriteBytes("fmt "u8);
        writer.WriteInt32LittleEndian(FormatChunkSize);
        writer.WriteUInt16LittleEndian(FormatPcm);
        writer.WriteUInt16LittleEndian((ushort)channels);
        writer.WriteInt32LittleEndian(sampleRate);
        writer.WriteInt32LittleEndian(checked(sampleRate * channels * BytesPerValue));
        writer.WriteUInt16LittleEndian((ushort)(channels * BytesPerValue));
        writer.WriteUInt16LittleEndian(8 * BytesPerValue);

        writer.WriteBytes("data"u8);
        writer.WriteInt32LittleEndian(dataSize);
        foreach (short value in values)
        {
            writer.WriteUInt16LittleEndian((ushort)value);
        }

        if (sampler is not null)
        {
            writer.WriteBytes("smpl"u8);
            writer.WriteInt32LittleEndian(samplerSize);
            WriteSampler(ref writer, sampler, sampleRate);
        }

        return file;
    }

    private static void WriteSampler(ref SpanWriter writer, WavSampler sampler, int sampleRate)
    {
        writer.WriteInt32LittleEndian(0); // manufacturer
        writer.WriteInt32LittleEndian(0); // product
        writer.WriteInt32LittleEndian(1_000_000_000 / sampleRate); // length of a frame in ns
        writer.WriteInt32LittleEndian(sampler.RootKey);
        writer.WriteInt32LittleEndian(0); // fraction of a semitone
        writer.WriteInt32LittleEndian(0); // SMPTE format
        writer.WriteInt32LittleEndian(0); // SMPTE offset
        writer.WriteInt32LittleEndian(sampler.LoopLength > 0 ? 1 : 0); // number of loops
        writer.WriteInt32LittleEndian(0); // size of data for a particular sampler
        if (sampler.LoopLength > 0)
        {
            writer.WriteInt32LittleEndian(0); // id
            writer.WriteInt32LittleEndian(0); // forward
            writer.WriteInt32LittleEndian(sampler.LoopStart);
            writer.WriteInt32LittleEndian(sampler.LoopStart + sampler.LoopLength - 1); // last frame, not the one after
            writer.WriteInt32LittleEndian(0); // fraction of a frame
            writer.WriteInt32LittleEndian(0); // repeat without end
        }
    }
}
