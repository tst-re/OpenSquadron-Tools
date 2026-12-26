using OpenSquadron.Core.Audio;
using OpenSquadron.Core.Formats.DatHdr;
using OpenSquadron.Core.Tests.Audio;

namespace OpenSquadron.Cli.Tests;

/// <summary>
/// <c>osq audio</c> through <see cref="Program.Run"/> on a synthetic game folder and an unpacked one. Tests that render
/// effects, songs or speech are skipped without <c>osqaudio.dll</c>.
/// </summary>
[Collection(NativeAudio.Collection)]
public sealed class AudioCommandTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "osq-cli-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string game;
    private readonly string unpacked;
    private readonly string outFolder;

    public AudioCommandTests()
    {
        (string Name, byte[] Data)[] sounds =
        [
            ("proj_SND", SoundSample.Project()),
            ("pool_SND", SoundSample.Pool()),
            ("sdir_SND", SoundSample.Directory()),
            ("samp_SND", SoundSample.Data()),
            ("title_SNG", SoundSample.Song()),
            ("hangar1_SNG", SoundSample.Song()),
            ("mymod_SNG", SoundSample.Song()),
        ];
        var sound = new DatNode { Name = "sound", Flags = DatEntryAttributes.Directory };
        sound.Children.AddRange(sounds.Select(
            s => new DatNode { Name = s.Name, Flags = DatEntryAttributes.Unknown02, Data = s.Data }));
        var package = new DatPackage { Name = "data" };
        package.Entries.Add(sound);
        package.Entries.Add(
            new DatNode { Name = "speech", Flags = DatEntryAttributes.Unknown02, Data = SoundSample.Speech() });
        (byte[] hdr, byte[] dat) = DatArchive.Write([package]);

        game = Path.Combine(root, "game");
        Directory.CreateDirectory(Path.Combine(game, "DATA", "OUT"));
        File.WriteAllBytes(Path.Combine(game, "DATA", "OUT", "DATA.HDR"), hdr);
        File.WriteAllBytes(Path.Combine(game, "DATA", "OUT", "DATA.DAT"), dat);

        unpacked = Path.Combine(root, "unpacked");
        Directory.CreateDirectory(Path.Combine(unpacked, "data", "sound"));
        foreach ((string name, byte[] data) in sounds)
        {
            File.WriteAllBytes(Path.Combine(unpacked, "data", "sound", name), data);
        }

        File.WriteAllBytes(Path.Combine(unpacked, "data", "speech"), SoundSample.Speech());
        outFolder = Path.Combine(root, "out");
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        int code = Program.Run(args, output, error);
        return (code, output.ToString(), error.ToString());
    }

    private string[] Exported() => [.. Directory.EnumerateFiles(outFolder, "*", SearchOption.AllDirectories)
        .Select(f => Path.GetRelativePath(outFolder, f).Replace('\\', '/')).Order(StringComparer.Ordinal)];

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void List_shows_every_kind(bool fromGame)
    {
        (int code, string output, string error) = Run("audio", "list", fromGame ? game : unpacked);

        Assert.Equal((Program.ExitSuccess, ""), (code, error));
        Assert.Equal(
            [
                "samples: 1",
                "     id   rate  key  seconds  loop",
                "      1  22050   60     0.00  0-99 of 100",
                "effects: 4",
                "     id  object        priority  volume  pan  key",
                "      1  macro 2             50     127   64   60",
                "      2  macro 1             50     127   64   60",
                "      3  macro 3             50     127   64   60",
                "      4  macro 4             50     127   64   60",
                "songs: 3",
                "  name              id  group   bytes",
                "  hangar1         proj_SND has no song 3",
                "  mymod           the game has no song with this name",
                "  title              2      1     428",
                "speech: 2",
                "  index   rate  seconds",
                "      0   8000     0.40",
                "      1  16000     0.40",
            ],
            output.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n'));
    }

    [Fact]
    public void List_of_one_kind_shows_only_that()
    {
        (int code, string output, _) = Run("audio", "list", game, "--kind", "speech");

        Assert.Equal(Program.ExitSuccess, code);
        Assert.StartsWith("speech: 2", output, StringComparison.Ordinal);
        Assert.DoesNotContain("songs", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Samples_are_exported_without_the_library()
    {
        (int code, string output, string error) = Run("audio", "export", game, outFolder, "--kind", "samples");

        Assert.Equal((Program.ExitSuccess, ""), (code, error));
        Assert.Equal($"Exported 1 sample to {outFolder}.{Environment.NewLine}", output);
        Assert.Equal(["samples/sample_001.wav"], Exported());
        Assert.Equal(
            WavWriter.Write(
                [.. Enumerable.Range(0, 100).Select(SoundSample.Value)], 1, 22050, new WavSampler(60, 0, 100)),
            File.ReadAllBytes(Path.Combine(outFolder, "samples", "sample_001.wav")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Export_writes_every_kind(bool fromGame)
    {
        NativeAudio.Require();

        (int code, string output, string error) = Run("audio", "export", fromGame ? game : unpacked, outFolder);

        Assert.Equal((Program.ExitSuccess, ""), (code, error));
        Assert.Contains("mymod: skipped, the game has no song with this name.", output, StringComparison.Ordinal);
        Assert.Contains("hangar1: skipped, proj_SND has no song 3.", output, StringComparison.Ordinal);
        Assert.Contains(
            "Exported 1 sample, 4 effects, 1 song, 2 speech recordings to ", output, StringComparison.Ordinal);
        Assert.Equal(
            [
                "effects/effect_001.wav", "effects/effect_002.wav", "effects/effect_003.wav",
                "effects/effect_004.wav", "samples/sample_001.wav", "songs/title.wav", "speech/speech_000.wav",
                "speech/speech_001.wav",
            ],
            Exported());
    }

    [Theory]
    [InlineData("samples", "1", "samples/sample_001.wav")]
    [InlineData("effects", "1", "effects/effect_001.wav")]
    [InlineData("songs", "TITLE", "songs/title.wav")]
    [InlineData("songs", "2", "songs/title.wav")]
    [InlineData("speech", "1", "speech/speech_001.wav")]
    public void Entry_selects_one(string kind, string entry, string file)
    {
        if (kind != "samples")
        {
            NativeAudio.Require();
        }

        (int code, _, string error) = Run("audio", "export", game, outFolder, "--kind", kind, "--entry", entry);

        Assert.Equal((Program.ExitSuccess, ""), (code, error));
        Assert.Equal([file], Exported());
    }

    [Theory]
    [InlineData("mymod", "the game has no song with this name")]
    [InlineData("hangar1", "proj_SND has no song 3")]
    public void Entry_that_cannot_be_played_is_an_error_and_writes_nothing(string entry, string problem)
    {
        NativeAudio.Require();

        (int code, _, string error) = Run("audio", "export", game, outFolder, "--kind", "songs", "--entry", entry);

        Assert.Equal(Program.ExitError, code);
        Assert.Contains(problem, error, StringComparison.Ordinal);
        Assert.False(Directory.Exists(outFolder));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void Stopped_effect_is_marked_and_lasts_as_long_as_asked(int id, bool stopped)
    {
        NativeAudio.Require();

        (int code, string output, string error) = Run(
            "audio", "export", game, outFolder, "--kind", "effects", "--entry", $"{id}", "--seconds", "2");

        Assert.Equal((Program.ExitSuccess, ""), (code, error));
        byte[] wav = File.ReadAllBytes(Path.Combine(outFolder, "effects", $"effect_00{id}.wav"));
        Assert.Equal((2, 22050), (BitConverter.ToInt16(wav, 22), BitConverter.ToInt32(wav, 24)));
        double seconds = BitConverter.ToInt32(wav, 40) / 4.0 / 22050;
        Assert.InRange(seconds, stopped ? 2 : 0.08, stopped ? 2.2 : 0.25);
        Assert.StartsWith(
            FormattableString.Invariant($"effect {id}: {seconds:F1} s{(stopped ? ", stopped" : "")}") +
            Environment.NewLine,
            output, StringComparison.Ordinal);
    }

    [Fact]
    public void Last_of_two_effects_with_the_same_id_is_exported()
    {
        // The second record of the table (macro 3) and the fourth one (macro 2, which ends on its own) get id 7.
        NativeAudio.Require();
        byte[] project = SoundSample.Project();
        project[SoundSample.EffectTableOffset + 4 + 12] = 7;
        project[SoundSample.EffectTableOffset + 4 + 36] = 7;
        File.WriteAllBytes(Path.Combine(unpacked, "data", "sound", "proj_SND"), project);

        (int code, string output, _) = Run(
            "audio", "export", unpacked, outFolder, "--kind", "effects", "--entry", "7", "--seconds", "1");

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Contains("effect 7: record skipped, a later one has the same id.", output, StringComparison.Ordinal);
        Assert.Contains("Exported 1 effect to ", output, StringComparison.Ordinal);
        Assert.DoesNotContain("stopped", output, StringComparison.Ordinal);
        Assert.Equal(["effects/effect_007.wav"], Exported());
    }

    [Theory]
    [InlineData(0x0009)] // a macro
    [InlineData(0x8009)] // a layer
    public void Effect_without_its_object_is_an_error_with_its_id(ushort objectId)
    {
        NativeAudio.Require();
        byte[] project = SoundSample.Project();
        BitConverter.TryWriteBytes(project.AsSpan(SoundSample.EffectTableOffset + 4 + 2), objectId);
        File.WriteAllBytes(Path.Combine(unpacked, "data", "sound", "proj_SND"), project);

        (int code, _, string error) = Run("audio", "export", unpacked, outFolder, "--kind", "effects");

        Assert.Equal(Program.ExitError, code);
        Assert.StartsWith("error: effect 4 of group 36: not in the loaded files.", error, StringComparison.Ordinal);
    }

    [Fact]
    public void First_of_two_samples_with_the_same_id_is_exported()
    {
        byte[] first = SoundSample.Directory();
        byte[] second = SoundSample.Directory(0, 8000, 60, 100, 0, 100);
        File.WriteAllBytes(Path.Combine(unpacked, "data", "sound", "sdir_SND"), [.. first[..24], .. second]);

        (int code, string output, _) = Run("audio", "export", unpacked, outFolder, "--kind", "samples");

        Assert.Equal(Program.ExitSuccess, code);
        Assert.Contains("sample 1: skipped, a second record with this id.", output, StringComparison.Ordinal);
        Assert.Contains("Exported 1 sample to ", output, StringComparison.Ordinal);
        byte[] wav = File.ReadAllBytes(Path.Combine(outFolder, "samples", "sample_001.wav"));
        Assert.Equal(22050, BitConverter.ToInt32(wav, 24));
    }

    [Fact]
    public void Unknown_entry_is_an_error_and_writes_nothing()
    {
        (int code, _, string error) = Run("audio", "export", game, outFolder, "--kind", "samples", "--entry", "9");

        Assert.Equal(Program.ExitError, code);
        Assert.Contains("There is no sample '9'.", error, StringComparison.Ordinal);
        Assert.False(Directory.Exists(outFolder));
    }

    [Fact]
    public void Missing_library_is_an_error_and_writes_nothing()
    {
        Assert.SkipWhen(
            AudioEngine.IsAvailable, "osqaudio.dll is beside the tests; this test runs without it, as in CI.");

        (int code, _, string error) = Run("audio", "export", game, outFolder);

        Assert.Equal(Program.ExitError, code);
        Assert.StartsWith("error: osqaudio.dll is not beside the program.", error, StringComparison.Ordinal);
        Assert.False(Directory.Exists(outFolder));
    }

    [Fact]
    public void Damaged_file_is_an_error_with_its_name()
    {
        File.WriteAllBytes(Path.Combine(unpacked, "data", "sound", "sdir_SND"), [1, 0]);

        (int code, _, string error) = Run("audio", "list", unpacked);

        Assert.Equal(Program.ExitError, code);
        Assert.StartsWith("error: sdir_SND: ", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("samp_SND", "samples")]
    [InlineData("proj_SND", "effects")]
    [InlineData("proj_SND", "songs")]
    [InlineData("speech", "speech")]
    public void Missing_file_is_named(string file, string kind)
    {
        foreach (string path in Directory.EnumerateFiles(unpacked, file, SearchOption.AllDirectories).ToList())
        {
            File.Delete(path);
        }

        (int code, _, string error) = Run("audio", "list", unpacked, "--kind", kind);

        Assert.Equal(Program.ExitError, code);
        Assert.Contains($"holds no {file}.", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Samples_without_the_sound_objects_are_exported_alone()
    {
        File.Delete(Path.Combine(unpacked, "data", "sound", "pool_SND"));
        File.Delete(Path.Combine(unpacked, "data", "speech"));
        foreach (string song in Directory.EnumerateFiles(unpacked, "*_SNG", SearchOption.AllDirectories).ToList())
        {
            File.Delete(song);
        }

        (int code, string output, string error) = Run("audio", "export", unpacked, outFolder);

        Assert.Equal((Program.ExitSuccess, ""), (code, error));
        Assert.Equal($"Exported 1 sample to {outFolder}.{Environment.NewLine}", output);
    }

    [Fact]
    public void Folder_with_only_speech_lists_only_speech()
    {
        Directory.Delete(Path.Combine(unpacked, "data", "sound"), recursive: true);

        (int code, string output, _) = Run("audio", "list", unpacked);

        Assert.Equal(Program.ExitSuccess, code);
        Assert.StartsWith("speech: 2", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Same_file_twice_is_an_error()
    {
        File.Copy(Path.Combine(unpacked, "data", "speech"), Path.Combine(unpacked, "speech"));

        (int code, _, string error) = Run("audio", "list", unpacked);

        Assert.Equal(Program.ExitError, code);
        Assert.Contains("holds more than one speech.", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Source_without_sound_and_full_output_folder_are_errors()
    {
        string empty = Path.Combine(root, "empty");
        Directory.CreateDirectory(empty);

        Assert.Contains("holds no sound files", Run("audio", "list", empty).Error, StringComparison.Ordinal);
        Assert.Contains("does not exist", Run("audio", "list", empty + "x").Error, StringComparison.Ordinal);
        Assert.Contains("is not empty", Run("audio", "export", game, unpacked).Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("audio", "list")]
    [InlineData("audio", "list", "a", "--kind", "sounds")]
    [InlineData("audio", "export", "a")]
    [InlineData("audio", "export", "a", "b", "--seconds", "0")]
    [InlineData("audio", "export", "a", "b", "--seconds", "601")]
    [InlineData("audio", "export", "a", "b", "--seconds", "x")]
    [InlineData("audio", "export", "a", "b", "--kind", "songs", "--seconds", "5")]
    [InlineData("audio", "export", "a", "b", "--kind", "effects", "--kind", "songs", "--seconds", "5")]
    [InlineData("audio", "export", "a", "b", "--entry", "1")]
    public void Wrong_arguments_print_the_usage(params string[] args)
    {
        (int code, string output, string error) = Run(args);

        Assert.Equal((Program.ExitUsage, ""), (code, output));
        Assert.Contains("Usage:", error, StringComparison.Ordinal);
    }
}
