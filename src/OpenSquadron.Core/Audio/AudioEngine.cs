using System.Runtime.InteropServices;
using OpenSquadron.Core.Interop;

namespace OpenSquadron.Core.Audio;

/// <summary>
/// Plays songs, sound effects and speech recordings of the game to memory, block by block, with the game's own sound
/// library <c>osqaudio.dll</c>.
/// </summary>
/// <remarks>
/// The library has one instance for each process: a second engine can be opened only after the first one is disposed.
/// Any thread may call; the calls wait for each other. One sound plays at a time, and a start ends the one before.
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/api/osqaudio.md">osqaudio</seealso>
public sealed class AudioEngine : IDisposable
{
    /// <summary>
    /// The number of channels of the rendered sound: left, then right.
    /// </summary>
    public const int Channels = OsqAudioApi.Channels;

    /// <summary>
    /// The output rate of the game, in Hz.
    /// </summary>
    public const int GameSampleRate = 22050;

    private static readonly Lock Gate = new();
    private bool disposed;

    private AudioEngine(int sampleRate, int blockFrames)
    {
        SampleRate = sampleRate;
        BlockFrames = blockFrames;
    }

    /// <summary>
    /// Gets the output rate in Hz.
    /// </summary>
    public int SampleRate { get; }

    /// <summary>
    /// Gets the number of frames in a block, about 20 ms.
    /// </summary>
    public int BlockFrames { get; }

    /// <summary>
    /// Gets a value indicating whether <c>osqaudio.dll</c> lies beside the program.
    /// </summary>
    public static bool IsAvailable => NativeLibraryResolver.Exists(OsqAudioApi.Library);

    /// <summary>
    /// Gets the state of the sound after the last block that was rendered.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The engine is disposed.</exception>
    public AudioState State
    {
        get
        {
            lock (Gate)
            {
                ObjectDisposedException.ThrowIf(disposed, this);
                ThrowIfFailed(OsqAudioApi.osqaudio_GetStatus(out uint state, out _), "state of the sound");
                return (AudioState)state;
            }
        }
    }

    /// <summary>
    /// Loads the library and starts it.
    /// </summary>
    /// <param name="sampleRate">Output rate in Hz: 11025, 22050 or 44100.</param>
    /// <returns>The engine; dispose it to stop the library.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The rate is another one.</exception>
    /// <exception cref="InvalidOperationException">Another engine is open.</exception>
    /// <exception cref="NativeLibraryException">The library is missing, has another version or does not
    /// start.</exception>
    public static AudioEngine Open(int sampleRate = GameSampleRate)
    {
        if (sampleRate is not (11025 or 22050 or 44100))
        {
            throw new ArgumentOutOfRangeException(nameof(sampleRate), sampleRate, "The rate is 11025, 22050 or 44100.");
        }

        lock (Gate)
        {
            NativeLibraryResolver.Load(OsqAudioApi.Library);
            CheckAbiVersion(OsqAudioApi.osqaudio_GetAbiVersion());
            OsqAudioResult result = OsqAudioApi.osqaudio_Open((uint)sampleRate, out uint blockFrames);
            if (result == OsqAudioResult.AlreadyOpen)
            {
                throw new InvalidOperationException("Another audio engine is open in this process.");
            }

            ThrowIfFailed(result, "start");
            return new AudioEngine(sampleRate, (int)blockFrames);
        }
    }

    /// <summary>
    /// Loads the audio groups, which songs and effects need. They replace those of an earlier call. The engine
    /// copies the files.
    /// </summary>
    /// <param name="project">Content of <c>proj_SND</c>.</param>
    /// <param name="pool">Content of <c>pool_SND</c>.</param>
    /// <param name="sampleDirectory">Content of <c>sdir_SND</c>.</param>
    /// <param name="sampleData">Content of <c>samp_SND</c>.</param>
    /// <exception cref="InvalidDataException">A file is refused; the message names it and the problem.</exception>
    /// <exception cref="NativeLibraryException">The library ran out of memory.</exception>
    /// <exception cref="ObjectDisposedException">The engine is disposed.</exception>
    public void LoadGroups(
        ReadOnlySpan<byte> project, ReadOnlySpan<byte> pool, ReadOnlySpan<byte> sampleDirectory,
        ReadOnlySpan<byte> sampleData)
    {
        ThrowIfEmpty(project, "proj_SND");
        ThrowIfEmpty(pool, "pool_SND");
        ThrowIfEmpty(sampleDirectory, "sdir_SND");
        ThrowIfEmpty(sampleData, "samp_SND");
        lock (Gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            OsqAudioResult result = OsqAudioApi.osqaudio_LoadGroups(
                project, (uint)project.Length, pool, (uint)pool.Length, sampleDirectory, (uint)sampleDirectory.Length,
                sampleData, (uint)sampleData.Length, out nint problem);
            string file = result switch
            {
                OsqAudioResult.Proj => "proj_SND",
                OsqAudioResult.Pool => "pool_SND",
                OsqAudioResult.Samples => "sdir_SND",
                _ => "audio groups",
            };
            Check(result, file, problem);
        }
    }

    /// <summary>
    /// Loads the speech bank. It replaces that of an earlier call. The engine copies the file.
    /// </summary>
    /// <param name="bank">Content of <c>speech</c>.</param>
    /// <returns>The number of recordings.</returns>
    /// <exception cref="InvalidDataException">The bank is refused; the message says why.</exception>
    /// <exception cref="NativeLibraryException">The library ran out of memory.</exception>
    /// <exception cref="ObjectDisposedException">The engine is disposed.</exception>
    public int LoadSpeech(ReadOnlySpan<byte> bank)
    {
        ThrowIfEmpty(bank, "speech");
        lock (Gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            Check(
                OsqAudioApi.osqaudio_LoadSpeech(bank, (uint)bank.Length, out uint count, out nint problem), "speech",
                problem);
            return (int)count;
        }
    }

    /// <summary>
    /// Starts a song at full volume.
    /// </summary>
    /// <param name="groupId">Id of the song group in <c>proj_SND</c>.</param>
    /// <param name="songId">Id of the song record in that group.</param>
    /// <param name="song">Content of the song file.</param>
    /// <param name="loop"><see langword="true"/> to play on as in the game; <see langword="false"/> to end where the
    /// song would loop.</param>
    /// <exception cref="InvalidDataException">The song is refused, or the group has no such song.</exception>
    /// <exception cref="NativeLibraryException">No groups are loaded, or the library ran out of memory.</exception>
    /// <exception cref="ObjectDisposedException">The engine is disposed.</exception>
    public void StartSong(int groupId, int songId, ReadOnlySpan<byte> song, bool loop)
    {
        string what = $"song {songId} of group {groupId}";
        ThrowIfEmpty(song, what);
        lock (Gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            Check(
                OsqAudioApi.osqaudio_StartSong(
                    (uint)groupId, (uint)songId, song, (uint)song.Length, loop ? 1u : 0u, out nint problem),
                what, problem);
        }
    }

    /// <summary>
    /// Starts a sound effect with the volume and pan of the effect table.
    /// </summary>
    /// <remarks>
    /// Many effects play until <see cref="Stop"/>. The library cannot tell them from long ones, so limit the time you
    /// render.
    /// </remarks>
    /// <param name="groupId">Id of the effect group in <c>proj_SND</c>.</param>
    /// <param name="effectId">Id of the effect in that group.</param>
    /// <exception cref="InvalidDataException">The group has no such effect, or the files lack what it
    /// plays.</exception>
    /// <exception cref="NativeLibraryException">No groups are loaded, or the library ran out of memory.</exception>
    /// <exception cref="ObjectDisposedException">The engine is disposed.</exception>
    public void StartEffect(int groupId, int effectId)
    {
        lock (Gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            Check(
                OsqAudioApi.osqaudio_StartEffect(
                    (uint)groupId, (uint)effectId, OsqAudioApi.Default, OsqAudioApi.Default),
                $"effect {effectId} of group {groupId}");
        }
    }

    /// <summary>
    /// Starts a speech recording at full volume.
    /// </summary>
    /// <param name="index">Index of the recording.</param>
    /// <exception cref="InvalidDataException">The bank has no such recording.</exception>
    /// <exception cref="NativeLibraryException">No bank is loaded, or the library ran out of memory.</exception>
    /// <exception cref="ObjectDisposedException">The engine is disposed.</exception>
    public void StartSpeech(int index)
    {
        lock (Gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            Check(OsqAudioApi.osqaudio_StartSpeech((uint)index), $"speech recording {index}");
        }
    }

    /// <summary>
    /// Ends the sound as the game does; render on until <see cref="State"/> is <see cref="AudioState.Stopped"/> to get
    /// its decay. A call while a song or effect decays fades it out within 17 ms. Without a sound nothing happens.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The engine is disposed.</exception>
    public void Stop()
    {
        lock (Gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            Check(OsqAudioApi.osqaudio_Stop(), "stop of the sound");
        }
    }

    /// <summary>
    /// Renders the next blocks. To find the end of a sound, render one block at a time and read <see cref="State"/>
    /// after each.
    /// </summary>
    /// <param name="values">Receives the frames, left value first. Its length is a multiple of
    /// <see cref="BlockFrames"/> times <see cref="Channels"/>.</param>
    /// <exception cref="ArgumentException">The length is not a multiple of a block.</exception>
    /// <exception cref="NativeLibraryException">The library did not mix a block.</exception>
    /// <exception cref="ObjectDisposedException">The engine is disposed.</exception>
    public void Render(Span<short> values)
    {
        if (values.Length % (BlockFrames * Channels) != 0)
        {
            throw new ArgumentException("The length is not a multiple of a block.", nameof(values));
        }

        lock (Gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            Check(OsqAudioApi.osqaudio_Render(values, (uint)(values.Length / Channels)), "block of sound");
        }
    }

    /// <summary>
    /// Stops the library and frees the loaded files.
    /// </summary>
    public void Dispose()
    {
        lock (Gate)
        {
            if (!disposed)
            {
                disposed = true;
                OsqAudioApi.osqaudio_Close();
            }
        }
    }

    /// <summary>
    /// Refuses a library with another interface than <see cref="OsqAudioApi"/> declares.
    /// </summary>
    /// <param name="version">The version the library reports.</param>
    /// <exception cref="NativeLibraryException">The version is another one.</exception>
    internal static void CheckAbiVersion(uint version)
    {
        if (version != OsqAudioApi.AbiVersion)
        {
            throw new NativeLibraryException(
                $"osqaudio.dll has interface version {version}, these tools need {OsqAudioApi.AbiVersion}. " +
                (version < OsqAudioApi.AbiVersion
                    ? "Update and build OpenSquadron, then build the tools again."
                    : "Update the tools, or build them with an older OpenSquadron."));
        }
    }

    /// <summary>
    /// Handles the result of a call on this engine. After <see cref="OsqAudioResult.Start"/> the library has closed
    /// itself, so this engine must not close it again: another one may be open by then.
    /// </summary>
    private void Check(OsqAudioResult result, string what, nint problem = 0)
    {
        disposed |= result == OsqAudioResult.Start;
        ThrowIfFailed(result, what, problem);
    }

    private static void ThrowIfEmpty(ReadOnlySpan<byte> file, string name)
    {
        if (file.IsEmpty)
        {
            throw new InvalidDataException($"{name}: the file is empty.");
        }
    }

    /// <summary>
    /// Turns an error into an exception: <see cref="InvalidDataException"/> for the caller's files,
    /// <see cref="NativeLibraryException"/> for everything else.
    /// </summary>
    private static void ThrowIfFailed(OsqAudioResult result, string what, nint problem = 0)
    {
        switch (result)
        {
            case OsqAudioResult.Ok:
                return;
            case OsqAudioResult.NotFound:
                throw new InvalidDataException($"{what}: not in the loaded files.");
            case OsqAudioResult.Proj or OsqAudioResult.Pool or OsqAudioResult.Samples or OsqAudioResult.Song
                or OsqAudioResult.Speech:
                throw new InvalidDataException($"{what}: {Marshal.PtrToStringUTF8(problem) ?? "refused"}.");
            default:
                throw new NativeLibraryException($"{what}: osqaudio.dll reports error {(int)result} ({result}).");
        }
    }
}
