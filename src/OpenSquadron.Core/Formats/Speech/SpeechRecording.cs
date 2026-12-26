namespace OpenSquadron.Core.Formats.Speech;

/// <summary>
/// A recording of the speech bank: its rate and length, without the coded sound.
/// </summary>
/// <param name="Index">Index in the entry table.</param>
/// <param name="SampleRate">Rate of the recording in Hz, 8000 or 16000.</param>
/// <param name="CodecFrameCount">Number of frames of the codec, silence included; at least 1.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/speech.md#stream-header">Speech
/// format</seealso>
public sealed record SpeechRecording(int Index, int SampleRate, int CodecFrameCount)
{
    /// <summary>
    /// The number of values in a frame of the codec.
    /// </summary>
    public const int ValuesPerCodecFrame = 160;

    /// <summary>
    /// Gets the number of values, mono, at <see cref="SampleRate"/>.
    /// </summary>
    public int ValueCount => CodecFrameCount * ValuesPerCodecFrame;

    /// <summary>
    /// Gets the length in seconds.
    /// </summary>
    public double Seconds => (double)ValueCount / SampleRate;
}
