using OpenSquadron.Core.Formats.Speech;
using OpenSquadron.Core.Interop;

namespace OpenSquadron.Core.Audio;

/// <summary>
/// Renders whole songs and speech recordings with an <see cref="AudioEngine"/>, ready for a sound file.
/// </summary>
public static class AudioRenderer
{
    /// <summary>
    /// The longest sound that is rendered, so that a damaged song cannot fill the memory. The longest song of the game
    /// takes less than 5 minutes.
    /// </summary>
    private const int MaxSeconds = 30 * 60;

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
