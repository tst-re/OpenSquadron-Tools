using OpenSquadron.Core.Formats.Speech;
using OpenSquadron.Core.Interop;

namespace OpenSquadron.Core.Audio;

/// <summary>
/// Renders whole songs, sound effects and speech recordings with an <see cref="AudioEngine"/>, ready for a sound file.
/// </summary>
public static class AudioRenderer
{
    /// <summary>
    /// The longest sound that is rendered, so that a damaged song cannot fill the memory. The longest song of the game
    /// takes less than 5 minutes.
    /// </summary>
    private const int MaxSeconds = 30 * 60;

    /// <summary>
    /// The time in seconds after which <see cref="RenderEffect"/> stops an effect, unless the caller names another one.
    /// Every effect of the game that ends on its own is shorter.
    /// </summary>
    public const int DefaultEffectSeconds = 10;

    /// <summary>
    /// The longest time in seconds an effect can play before it is stopped.
    /// </summary>
    public const int MaxEffectSeconds = 600;

    /// <summary>
    /// The decay of a stopped effect, in seconds, after which it is faded out. The longest one of the game takes less
    /// than 2 seconds.
    /// </summary>
    private const int MaxDecaySeconds = 5;

    /// <summary>
    /// Blocks within which the second stop has to end an effect. It takes 17 ms, less than a block.
    /// </summary>
    private const int FadeBlocks = 5;

    /// <summary>
    /// Renders one pass of a song and the decay of its last notes.
    /// </summary>
    /// <param name="engine">An engine with the audio groups loaded.</param>
    /// <param name="groupId">Id of the song group in <c>proj_SND</c>.</param>
    /// <param name="songId">Id of the song record in that group.</param>
    /// <param name="song">Content of the song file.</param>
    /// <returns>The sound in stereo, left value first. The last block, about 20 ms, is faded out: a small offset can
    /// remain when the last voice ends.</returns>
    /// <exception cref="InvalidDataException">The song is refused, the group has no such song, or it plays for more
    /// than 30 minutes.</exception>
    /// <exception cref="NativeLibraryException">The library ran out of memory.</exception>
    /// <exception cref="ObjectDisposedException">The engine is disposed.</exception>
    public static short[] RenderSong(AudioEngine engine, int groupId, int songId, ReadOnlySpan<byte> song) =>
        RenderSong(engine, groupId, songId, song, MaxSeconds);

    /// <summary>
    /// Renders a song as <see cref="RenderSong(AudioEngine, int, int, ReadOnlySpan{byte})"/> does, with another limit.
    /// </summary>
    internal static short[] RenderSong(
        AudioEngine engine, int groupId, int songId, ReadOnlySpan<byte> song, int maxSeconds)
    {
        ArgumentNullException.ThrowIfNull(engine);
        engine.StartSong(groupId, songId, song, loop: false);
        short[] values = RenderToEnd(engine, $"song {songId} of group {groupId}", maxSeconds);
        FadeOut(values.AsSpan(Math.Max(0, values.Length - (engine.BlockFrames * AudioEngine.Channels))));
        return values;
    }

    /// <summary>
    /// Renders a sound effect with the volume and pan of the effect table. An effect that still plays after
    /// <paramref name="maxSeconds"/> is stopped as the game does, and its decay follows. One that already decays by
    /// then is faded out within 17 ms.
    /// </summary>
    /// <param name="engine">An engine with the audio groups loaded.</param>
    /// <param name="groupId">Id of the effect group in <c>proj_SND</c>.</param>
    /// <param name="effectId">Id of the effect in that group.</param>
    /// <param name="maxSeconds">Time before the stop, 1 to <see cref="MaxEffectSeconds"/>.</param>
    /// <returns>The sound without the silence at its end. When a small offset remains at the end, one more block, about
    /// 20 ms, brings it to 0.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxSeconds"/> is out of range.</exception>
    /// <exception cref="InvalidDataException">The group has no such effect, or the files lack what it
    /// plays.</exception>
    /// <exception cref="NativeLibraryException">The library ran out of memory.</exception>
    /// <exception cref="ObjectDisposedException">The engine is disposed.</exception>
    public static RenderedEffect RenderEffect(
        AudioEngine engine, int groupId, int effectId, int maxSeconds = DefaultEffectSeconds)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxSeconds, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxSeconds, MaxEffectSeconds);
        (short[] values, bool wasStopped) = RenderEffectBlocks(
            engine, groupId, effectId, Blocks(engine, maxSeconds), Blocks(engine, MaxDecaySeconds));
        return new RenderedEffect(EndAtZero(values, engine.BlockFrames), wasStopped);
    }

    /// <summary>
    /// Renders the blocks of an effect as the library gives them.
    /// </summary>
    /// <param name="engine">An engine with the audio groups loaded.</param>
    /// <param name="groupId">Id of the effect group.</param>
    /// <param name="effectId">Id of the effect.</param>
    /// <param name="maxBlocks">Blocks before the effect is stopped.</param>
    /// <param name="maxDecayBlocks">Blocks of its decay before it is stopped again, which fades it out.</param>
    internal static (short[] Values, bool WasStopped) RenderEffectBlocks(
        AudioEngine engine, int groupId, int effectId, int maxBlocks, int maxDecayBlocks)
    {
        engine.StartEffect(groupId, effectId);
        int blockValues = engine.BlockFrames * AudioEngine.Channels;
        var values = new short[256 * blockValues];
        int blocks = 0;
        for (; engine.State != AudioState.Stopped; ++blocks)
        {
            if (blocks == maxBlocks || blocks == maxBlocks + maxDecayBlocks)
            {
                engine.Stop();
            }
            else if (blocks > maxBlocks + maxDecayBlocks + FadeBlocks)
            {
                throw new InvalidDataException($"effect {effectId} of group {groupId}: it does not end.");
            }

            int length = blocks * blockValues;
            if (length == values.Length)
            {
                Array.Resize(ref values, 2 * length);
            }

            engine.Render(values.AsSpan(length, blockValues));
        }

        return (values[..(blocks * blockValues)], blocks > maxBlocks);
    }

    /// <summary>
    /// Renders a speech recording without the silence before it.
    /// </summary>
    /// <param name="engine">An engine with the speech bank loaded.</param>
    /// <param name="recording">The recording, from <see cref="SpeechBank.Read"/> of the same bank.</param>
    /// <returns>The sound in mono at the rate of the engine: the right channel. The left one is the same sound,
    /// 1.6 % lower.</returns>
    /// <exception cref="InvalidDataException">The bank has no such recording, or it does not begin where it
    /// should.</exception>
    /// <exception cref="NativeLibraryException">The library ran out of memory.</exception>
    /// <exception cref="ObjectDisposedException">The engine is disposed.</exception>
    public static short[] RenderSpeech(AudioEngine engine, SpeechRecording recording)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(recording);
        engine.StartSpeech(recording.Index);
        short[] values = RenderToEnd(engine, $"speech recording {recording.Index}", MaxSeconds);

        // The library fills its buffer before the sound begins, always for the same number of blocks (speech.md,
        // "Playback buffer").
        int silentBlocks = recording.SampleRate == 8000 ? 3 : 6;
        long frames = (((long)recording.ValueCount * engine.SampleRate) + recording.SampleRate - 1) /
            recording.SampleRate;
        return TrimSpeech(values, silentBlocks * engine.BlockFrames, frames, recording.Index);
    }

    /// <summary>
    /// Fades a stereo sound to 0, in a straight line.
    /// </summary>
    internal static void FadeOut(Span<short> values)
    {
        int frames = values.Length / AudioEngine.Channels;
        for (int i = 0; i < values.Length; ++i)
        {
            values[i] = (short)(values[i] * (frames - 1 - (i / AudioEngine.Channels)) / frames);
        }
    }

    /// <summary>
    /// Cuts the frames of 0 at the end of a stereo sound. Without such frames, adds a block that goes from the last
    /// values to 0.
    /// </summary>
    internal static short[] EndAtZero(short[] values, int blockFrames)
    {
        int length = AudioEngine.Channels *
            ((values.AsSpan().LastIndexOfAnyExcept((short)0) + AudioEngine.Channels) / AudioEngine.Channels);
        if (length < values.Length || length == 0)
        {
            return values[..length];
        }

        var ended = new short[length + (blockFrames * AudioEngine.Channels)];
        values.CopyTo(ended, 0);
        for (int i = length; i < ended.Length; ++i)
        {
            ended[i] = ended[i - AudioEngine.Channels];
        }

        FadeOut(ended.AsSpan(length));
        return ended;
    }

    /// <summary>
    /// Takes the right channel of a recording, from the end of the silence before it to its length, or to the last
    /// value that is not 0 when that is later.
    /// </summary>
    /// <param name="values">The rendered sound, stereo.</param>
    /// <param name="silentFrames">Length of the silence before the recording.</param>
    /// <param name="frames">Length of the recording.</param>
    /// <param name="index">Index of the recording, for the error message.</param>
    /// <exception cref="InvalidDataException">There is sound where the silence should be. Cutting it would lose a part
    /// of the recording.</exception>
    internal static short[] TrimSpeech(ReadOnlySpan<short> values, int silentFrames, long frames, int index)
    {
        ReadOnlySpan<short> silence = values[..Math.Min(silentFrames * AudioEngine.Channels, values.Length)];
        if (silence.ContainsAnyExcept((short)0))
        {
            throw new InvalidDataException($"speech recording {index}: it begins before the expected silence ends.");
        }

        ReadOnlySpan<short> sound = values[silence.Length..];
        int last = sound.LastIndexOfAnyExcept((short)0) / AudioEngine.Channels;
        var mono = new short[Math.Min(Math.Max(frames, last + 1), sound.Length / AudioEngine.Channels)];
        for (int i = 0; i < mono.Length; ++i)
        {
            mono[i] = sound[(i * AudioEngine.Channels) + 1];
        }

        return mono;
    }

    /// <summary>
    /// Gets the number of blocks that hold a time.
    /// </summary>
    private static int Blocks(AudioEngine engine, int seconds) =>
        ((seconds * engine.SampleRate) + engine.BlockFrames - 1) / engine.BlockFrames;

    private static short[] RenderToEnd(AudioEngine engine, string what, int maxSeconds)
    {
        int blockValues = engine.BlockFrames * AudioEngine.Channels;
        int maxValues = maxSeconds * engine.SampleRate * AudioEngine.Channels;
        var values = new short[256 * blockValues];
        int length = 0;
        while (engine.State != AudioState.Stopped)
        {
            if (length > maxValues)
            {
                throw new InvalidDataException($"{what}: it plays for more than {maxSeconds} seconds.");
            }

            if (length == values.Length)
            {
                Array.Resize(ref values, 2 * length);
            }

            engine.Render(values.AsSpan(length, blockValues));
            length += blockValues;
        }

        return values[..length];
    }
}
