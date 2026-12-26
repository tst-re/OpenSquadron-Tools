using OpenSquadron.Core.Audio;
using OpenSquadron.Core.Formats.Snd;
using OpenSquadron.Core.Formats.Speech;

namespace OpenSquadron.Cli;

/// <summary>
/// The sound files <c>osq audio</c> works on, from the game folder or a folder unpacked by <c>osq dat unpack</c>.
/// </summary>
internal sealed class AudioSource
{
    private const string SongSuffix = "_SNG";
    private const string ProjectName = "proj_SND";
    private const string PoolName = "pool_SND";
    private const string DirectoryName = "sdir_SND";
    private const string DataName = "samp_SND";
    private const string SpeechName = "speech";

    private readonly string path;
    private readonly Dictionary<string, Func<byte[]>> files = new(StringComparer.OrdinalIgnoreCase);
    private readonly SortedDictionary<string, Func<byte[]>> songs = new(StringComparer.OrdinalIgnoreCase);

    private AudioSource(string path)
    {
        this.path = path;
    }

    /// <summary>
    /// Gets a value indicating whether the source holds samples.
    /// </summary>
    public bool HasSamples => files.ContainsKey(DirectoryName);

    /// <summary>
    /// Gets a value indicating whether the source holds the audio groups, which list the effects, and the sound objects
    /// they play.
    /// </summary>
    public bool HasEffects => files.ContainsKey(ProjectName) && files.ContainsKey(PoolName);

    /// <summary>
    /// Gets a value indicating whether the source holds songs.
    /// </summary>
    public bool HasSongs => songs.Count > 0;

    /// <summary>
    /// Gets a value indicating whether the source holds the speech bank.
    /// </summary>
    public bool HasSpeech => files.ContainsKey(SpeechName);

    /// <summary>
    /// Finds the sound files of a source.
    /// </summary>
    /// <param name="path">The game folder, a folder with <c>DATA.HDR</c>, or an unpacked folder.</param>
    /// <returns>The source.</returns>
    /// <exception cref="IOException">The folder does not exist, holds no sound file, or holds one twice.</exception>
    /// <exception cref="InvalidDataException">The archive is damaged.</exception>
    public static AudioSource Open(string path)
    {
        if (!Directory.Exists(path))
        {
            throw new DirectoryNotFoundException($"The folder '{path}' does not exist.");
        }

        var source = new AudioSource(path);
        foreach ((string file, Func<byte[]> read) in GameDataFiles.Enumerate(path))
        {
            string name = file[(file.LastIndexOf('/') + 1)..];
            bool added = name.Length > SongSuffix.Length &&
                name.EndsWith(SongSuffix, StringComparison.OrdinalIgnoreCase)
                    ? source.songs.TryAdd(name[..^SongSuffix.Length], read)
                    : !IsSoundFile(name) || source.files.TryAdd(name, read);
            if (!added)
            {
                throw new IOException($"'{path}' holds more than one {name}.");
            }
        }

        if (!source.HasSamples && !source.HasEffects && !source.HasSongs && !source.HasSpeech)
        {
            throw new IOException(
                $"'{path}' holds no sound files (sdir_SND, proj_SND with pool_SND, *_SNG or speech).");
        }

        return source;
    }

    /// <summary>
    /// Reads the samples.
    /// </summary>
    /// <returns>The samples with their data.</returns>
    /// <exception cref="IOException">A file is missing.</exception>
    /// <exception cref="InvalidDataException">A file is damaged.</exception>
    public SndSampleBank ReadSamples() => SndSampleBank.Read(ReadFile(DirectoryName), ReadFile(DataName));

    /// <summary>
    /// Reads the sound effects.
    /// </summary>
    /// <returns>The effects, by id. Effects with the same id keep their stored order.</returns>
    /// <exception cref="IOException"><c>proj_SND</c> is missing.</exception>
    /// <exception cref="InvalidDataException"><c>proj_SND</c> is damaged.</exception>
    public List<SndEffect> ReadEffects() =>
        [.. SndProject.ReadEffects(ReadFile(ProjectName)).OrderBy(effect => effect.EffectId)];

    /// <summary>
    /// Reads the songs with their ids, by name.
    /// </summary>
    /// <returns>The songs, also those that cannot be played (<see cref="AudioSong.Problem"/>).</returns>
    /// <exception cref="IOException">There is no song, or <c>proj_SND</c> is missing.</exception>
    /// <exception cref="InvalidDataException"><c>proj_SND</c> is damaged.</exception>
    public List<AudioSong> ReadSongs()
    {
        if (!HasSongs)
        {
            throw Missing("*_SNG");
        }

        List<SndSongRecord> records = SndProject.ReadSongRecords(ReadFile(ProjectName));
        return [.. songs.Select(song =>
        {
            int? id = SongTable.FindId(song.Key);
            return new AudioSong(song.Key, id, records.Find(r => r.SongId == id)?.GroupId, song.Value());
        })];
    }

    /// <summary>
    /// Reads the table of the speech recordings.
    /// </summary>
    /// <returns>The recordings, by index.</returns>
    /// <exception cref="IOException">The speech bank is missing.</exception>
    /// <exception cref="InvalidDataException">The speech bank is damaged.</exception>
    public List<SpeechRecording> ReadSpeech() => SpeechBank.Read(ReadFile(SpeechName));

    /// <summary>
    /// Loads the audio groups into an engine.
    /// </summary>
    /// <param name="engine">The engine.</param>
    /// <exception cref="IOException">A file is missing.</exception>
    /// <exception cref="InvalidDataException">A file is damaged.</exception>
    public void LoadGroups(AudioEngine engine) => engine.LoadGroups(
        ReadFile(ProjectName), ReadFile(PoolName), ReadFile(DirectoryName), ReadFile(DataName));

    /// <summary>
    /// Loads the speech bank into an engine.
    /// </summary>
    /// <param name="engine">The engine.</param>
    /// <exception cref="IOException">The speech bank is missing.</exception>
    /// <exception cref="InvalidDataException">The speech bank is damaged.</exception>
    public void LoadSpeech(AudioEngine engine) => engine.LoadSpeech(ReadFile(SpeechName));

    private static bool IsSoundFile(string name) =>
        ((string[])[ProjectName, PoolName, DirectoryName, DataName, SpeechName])
            .Contains(name, StringComparer.OrdinalIgnoreCase);

    private byte[] ReadFile(string name) =>
        files.TryGetValue(name, out Func<byte[]>? read) ? read() : throw Missing(name);

    private FileNotFoundException Missing(string name) => new($"'{path}' holds no {name}.");
}
