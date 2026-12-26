using System.CommandLine;
using System.Globalization;
using OpenSquadron.Core.Audio;
using OpenSquadron.Core.Formats.Snd;
using OpenSquadron.Core.Formats.Speech;

namespace OpenSquadron.Cli;

/// <summary>
/// <c>osq audio</c>: list the samples, songs and speech recordings of the game and export them as WAV files.
/// </summary>
internal static class AudioCommand
{
    private const string Samples = "samples";
    private const string Songs = "songs";
    private const string Speech = "speech";

    /// <summary>
    /// Creates the <c>audio</c> command group.
    /// </summary>
    /// <param name="output">Receives the commands' normal output.</param>
    /// <returns>The command.</returns>
    public static Command Create(TextWriter output)
    {
        var source = new Argument<string>("source")
        {
            Description = "The game folder, or a folder unpacked by osq dat unpack.",
        };
        var outFolder = new Argument<string>("out-folder") { Description = "Empty or missing output folder." };
        var kind = new Option<string>("--kind")
        {
            Description = "Only this kind: samples (instruments and effects, as stored), songs or speech.",
        };
        kind.AcceptOnlyFromAmong(Samples, Songs, Speech);
        var entry = new Option<string>("--entry")
        {
            Description = "Export only this one, with --kind: the id of a sample, the name or id of a song, or the " +
                "index of a speech recording.",
        };

        var list = new Command("list", "List the samples, songs and speech recordings of <source>.") { source, kind };
        list.SetAction(result => List(result.GetRequiredValue(source), result.GetValue(kind), output));

        var export = new Command("export", "Write the sounds of <source> to <out-folder> as WAV files.")
        {
            source,
            outFolder,
            kind,
            entry,
        };
        export.Validators.Add(result =>
        {
            if (result.GetResult(entry) is not null && result.GetResult(kind) is null)
            {
                result.AddError("--entry needs --kind.");
            }
        });
        export.SetAction(result => Export(
            result.GetRequiredValue(source),
            result.GetRequiredValue(outFolder),
            result.GetValue(kind),
            result.GetValue(entry),
            output));

        return new Command("audio", "List and export the game's samples, songs and speech.") { list, export };
    }

    private static int List(string sourcePath, string? kind, TextWriter output)
    {
        AudioSource source = AudioSource.Open(sourcePath);
        if (Includes(kind, Samples, source.HasSamples))
        {
            IReadOnlyList<SndSample> samples = source.ReadSamples().Samples;
            output.WriteLine($"{Samples}: {samples.Count}");
            output.WriteLine("     id   rate  key  seconds  loop");
            foreach (SndSample sample in samples)
            {
                string loop = sample.HasLoop
                    ? $"{sample.LoopStart}-{sample.LoopStart + sample.LoopLength - 1} of {sample.ValueCount}"
                    : "-";
                output.WriteLine(Format(
                    $"  {sample.Id,5}  {sample.SampleRate,5}  {sample.RootKey,3}  {sample.Seconds,7:F2}  {loop}"));
            }
        }

        if (Includes(kind, Songs, source.HasSongs))
        {
            List<AudioSong> songs = source.ReadSongs();
            output.WriteLine($"{Songs}: {songs.Count}");
            output.WriteLine("  name              id  group   bytes");
            foreach (AudioSong song in songs)
            {
                output.WriteLine(song.Problem is null
                    ? $"  {song.Name,-14}  {song.Id,4}  {song.GroupId,5}  {song.Data.Length,6}"
                    : $"  {song.Name,-14}  {song.Problem}");
            }
        }

        if (Includes(kind, Speech, source.HasSpeech))
        {
            List<SpeechRecording> recordings = source.ReadSpeech();
            output.WriteLine($"{Speech}: {recordings.Count}");
            output.WriteLine("  index   rate  seconds");
            foreach (SpeechRecording recording in recordings)
            {
                output.WriteLine(Format(
                    $"  {recording.Index,5}  {recording.SampleRate,5}  {recording.Seconds,7:F2}"));
            }
        }

        return Program.ExitSuccess;
    }

    private static int Export(string sourcePath, string outFolder, string? kind, string? entry, TextWriter output)
    {
        if (Directory.Exists(outFolder) && Directory.EnumerateFileSystemEntries(outFolder).Any())
        {
            throw new IOException($"Output folder '{outFolder}' is not empty.");
        }

        AudioSource source = AudioSource.Open(sourcePath);
        bool withSongs = Includes(kind, Songs, source.HasSongs);
        bool withSpeech = Includes(kind, Speech, source.HasSpeech);

        // Opened first: without the library nothing is written. Samples do not need it.
        using AudioEngine? engine = withSongs || withSpeech ? AudioEngine.Open() : null;
        var counts = new List<string>();
        if (Includes(kind, Samples, source.HasSamples))
        {
            counts.Add(Count(ExportSamples(source, outFolder, entry, output), "sample"));
        }

        if (withSongs)
        {
            counts.Add(Count(ExportSongs(source, engine!, outFolder, entry, output), "song"));
        }

        if (withSpeech)
        {
            counts.Add(Count(ExportSpeech(source, engine!, outFolder, entry), "speech recording"));
        }

        output.WriteLine($"Exported {string.Join(", ", counts)} to {outFolder}.");
        return Program.ExitSuccess;
    }

    private static int ExportSamples(AudioSource source, string outFolder, string? entry, TextWriter output)
    {
        SndSampleBank bank = source.ReadSamples();
        List<SndSample> samples = Select(bank.Samples, entry, sample => IsNumber(entry, sample.Id), "sample");
        string folder = Path.Combine(outFolder, Samples);
        Directory.CreateDirectory(folder);
        var ids = new HashSet<int>();
        foreach (SndSample sample in samples)
        {
            // The game registers the first record of an id and ignores the others.
            if (!ids.Add(sample.Id))
            {
                output.WriteLine($"sample {sample.Id}: skipped, a second record with this id.");
                continue;
            }

            byte[] wav = WavWriter.Write(
                bank.GetValues(sample), 1, sample.SampleRate,
                new WavSampler(sample.RootKey, sample.LoopStart, sample.LoopLength));
            File.WriteAllBytes(Path.Combine(folder, $"sample_{sample.Id:D3}.wav"), wav);
        }

        return ids.Count;
    }

    private static int ExportSongs(
        AudioSource source, AudioEngine engine, string outFolder, string? entry, TextWriter output)
    {
        List<AudioSong> songs = Select(
            source.ReadSongs(), entry,
            song => string.Equals(song.Name, entry, StringComparison.OrdinalIgnoreCase) || IsNumber(entry, song.Id),
            "song");
        if (entry is not null && songs[0].Problem is string problem)
        {
            throw new IOException($"The song '{entry}' cannot be exported: {problem}.");
        }

        source.LoadGroups(engine);
        string folder = Path.Combine(outFolder, Songs);
        Directory.CreateDirectory(folder);
        int exported = 0;
        foreach (AudioSong song in songs)
        {
            if (song.Problem is not null)
            {
                output.WriteLine($"{song.Name}: skipped, {song.Problem}.");
                continue;
            }

            short[] values = AudioRenderer.RenderSong(engine, song.GroupId!.Value, song.Id!.Value, song.Data);
            File.WriteAllBytes(
                Path.Combine(folder, song.Name + ".wav"),
                WavWriter.Write(values, AudioEngine.Channels, engine.SampleRate));
            double seconds = (double)values.Length / AudioEngine.Channels / engine.SampleRate;
            output.WriteLine(Format($"{song.Name}: {seconds:F1} s"));
            ++exported;
        }

        return exported;
    }

    private static int ExportSpeech(AudioSource source, AudioEngine engine, string outFolder, string? entry)
    {
        List<SpeechRecording> recordings = Select(
            source.ReadSpeech(), entry, recording => IsNumber(entry, recording.Index), "speech recording");
        source.LoadSpeech(engine);
        string folder = Path.Combine(outFolder, Speech);
        Directory.CreateDirectory(folder);
        foreach (SpeechRecording recording in recordings)
        {
            File.WriteAllBytes(
                Path.Combine(folder, $"speech_{recording.Index:D3}.wav"),
                WavWriter.Write(AudioRenderer.RenderSpeech(engine, recording), 1, engine.SampleRate));
        }

        return recordings.Count;
    }

    /// <summary>
    /// Tells whether a command handles a kind: the one the user asked for, else every kind the source holds.
    /// </summary>
    private static bool Includes(string? wanted, string kind, bool present) =>
        wanted is null ? present : wanted == kind;

    private static List<T> Select<T>(IReadOnlyList<T> all, string? entry, Func<T, bool> matches, string noun)
    {
        List<T> selected = entry is null ? [.. all] : [.. all.Where(matches)];
        return selected.Count > 0 || entry is null ? selected : throw new IOException($"There is no {noun} '{entry}'.");
    }

    private static bool IsNumber(string? text, int? number) =>
        number is not null && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value) &&
        value == number;

    private static string Count(int count, string noun) => $"{count} {noun}{(count == 1 ? "" : "s")}";

    private static string Format(FormattableString text) => FormattableString.Invariant(text);
}
