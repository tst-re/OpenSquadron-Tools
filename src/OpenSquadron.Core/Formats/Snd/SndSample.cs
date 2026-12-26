namespace OpenSquadron.Core.Formats.Snd;

/// <summary>
/// A record of the sample directory <c>sdir_SND</c>: a piece of 16-bit mono PCM audio in <c>samp_SND</c>
/// (<c>snd_SampleSdirEntry</c> in <c>src/libs/engine/audio/snd/include/snd/snd_types.h</c>).
/// </summary>
/// <param name="Id">The sample id.</param>
/// <param name="DataOffset">Byte offset of the first value in <c>samp_SND</c>.</param>
/// <param name="SampleRate">Values per second at <paramref name="RootKey"/>.</param>
/// <param name="RootKey">The key that plays the sample at its own rate; 60 is middle C.</param>
/// <param name="ValueCount">Number of values, at least 1.</param>
/// <param name="LoopStart">First value of the loop; without meaning when <paramref name="LoopLength"/> is 0.</param>
/// <param name="LoopLength">Number of values in the loop; 0 = no loop.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/snd.md#sample-directory-sdir_snd">SND
/// format</seealso>
public sealed record SndSample(
    int Id, uint DataOffset, int SampleRate, int RootKey, int ValueCount, int LoopStart, int LoopLength)
{
    /// <summary>
    /// Gets a value indicating whether the sample has a loop.
    /// </summary>
    public bool HasLoop => LoopLength > 0;

    /// <summary>
    /// Gets the length in seconds when the sample plays once at its own rate.
    /// </summary>
    public double Seconds => (double)ValueCount / SampleRate;
}
