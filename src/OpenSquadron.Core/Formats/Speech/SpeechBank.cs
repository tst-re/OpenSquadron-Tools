using System.Buffers.Binary;
using OpenSquadron.Core.Binary;

namespace OpenSquadron.Core.Formats.Speech;

/// <summary>
/// Reads the entry table and the stream headers of the speech bank, the file <c>speech</c>. The coded sound is
/// decoded by <c>osqaudio.dll</c> (<see cref="Audio.AudioEngine"/>).
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/speech.md">Speech format</seealso>
public static class SpeechBank
{
    private const string FileName = "speech";
    private const int StreamHeaderSize = 12;
    private const int FrameCountOffset = 4;

    /// <summary>
    /// Reads the recordings of a bank.
    /// </summary>
    /// <param name="bank">Content of the file.</param>
    /// <returns>The recordings, by index.</returns>
    /// <exception cref="InvalidDataException">The table or a stream header is damaged.</exception>
    public static List<SpeechRecording> Read(ReadOnlySpan<byte> bank)
    {
        var reader = new SpanReader(bank, FileName);
        uint count = reader.ReadUInt32BigEndian("entryCount");

        // The whole table first, so a damaged count allocates nothing.
        ReadOnlySpan<byte> table = reader.Slice(4, 4L * count, "entry table");
        var recordings = new List<SpeechRecording>((int)count);
        for (int i = 0; i < (int)count; ++i)
        {
            uint entry = BinaryPrimitives.ReadUInt32BigEndian(table[(4 * i)..]);
            ReadOnlySpan<byte> header = reader.Slice(entry & 0xFFFFFF, StreamHeaderSize, $"stream {i}");
            int frames = BinaryPrimitives.ReadUInt16BigEndian(header[FrameCountOffset..]);
            if (frames == 0)
            {
                throw new InvalidDataException($"{FileName}: stream {i} has no frames.");
            }

            recordings.Add(new SpeechRecording(i, entry >> 24 == 0 ? 8000 : 16000, frames));
        }

        return recordings;
    }
}
