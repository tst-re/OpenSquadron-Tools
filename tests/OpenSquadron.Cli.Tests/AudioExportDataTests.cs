using System.Runtime.InteropServices;
using OpenSquadron.Core.Audio;
using OpenSquadron.Core.Formats.Snd;
using OpenSquadron.Core.Formats.Speech;
using OpenSquadron.Core.Tests;
using OpenSquadron.Core.Tests.Audio;

namespace OpenSquadron.Cli.Tests;

/// <summary>
/// Data level: <c>osq audio export</c> writes every sample, effect, song and speech recording of the player's game (see
/// <see cref="GameData"/>). The files take about 530 MB in the temporary folder while the test runs.
/// </summary>
[Trait("Category", "Data")]
[Collection(NativeAudio.Collection)]
public class AudioExportDataTests
{
    [Fact]
    public void Every_sound_of_the_game_is_exported()
    {
        string game = GameData.Folder;
        NativeAudio.Require();
        using var folder = new TempFolder();
        using var output = new StringWriter();
        using var error = new StringWriter();

        int code = Program.Run(["audio", "export", game, folder.Path], output, error);

        Assert.Equal((Program.ExitSuccess, ""), (code, error.ToString()));
        Assert.DoesNotContain("skipped", output.ToString(), StringComparison.Ordinal);
        AudioSource source = AudioSource.Open(game);
        var expected = new List<string>();

        SndSampleBank bank = source.ReadSamples();
        foreach (SndSample sample in bank.Samples)
        {
            expected.Add($"samples/sample_{sample.Id:D3}.wav");
            short[] values = ReadWav(folder.Path, expected[^1], 1, sample.SampleRate);
            Assert.Equal(bank.GetValues(sample), values);
        }

        // Effects and recordings also value for value: a second render of them takes a few seconds.
        using AudioEngine engine = AudioEngine.Open();
        source.LoadGroups(engine);
        foreach (SndEffect effect in source.ReadEffects())
        {
            expected.Add($"effects/effect_{effect.EffectId:D3}.wav");
            short[] values = ReadWav(folder.Path, expected[^1], AudioEngine.Channels, AudioEngine.GameSampleRate);
            RenderedEffect rendered = AudioRenderer.RenderEffect(engine, effect.GroupId, effect.EffectId);
            Assert.Equal(rendered.Values.Span, values);
            Assert.True(values.Max() > 1000, $"Effect {effect.EffectId} is silent.");
        }

        foreach (AudioSong song in source.ReadSongs())
        {
            expected.Add($"songs/{song.Name}.wav");
            short[] values = ReadWav(folder.Path, expected[^1], AudioEngine.Channels, AudioEngine.GameSampleRate);
            Assert.True(values.Length > AudioEngine.GameSampleRate / 2, $"{song.Name} is too short.");
            Assert.Equal([0, 0], values[^2..]);
        }

        source.LoadSpeech(engine);
        foreach (SpeechRecording recording in source.ReadSpeech())
        {
            expected.Add($"speech/speech_{recording.Index:D3}.wav");
            short[] values = ReadWav(folder.Path, expected[^1], 1, AudioEngine.GameSampleRate);
            Assert.Equal(AudioRenderer.RenderSpeech(engine, recording), values);
            Assert.InRange(values.Length / (double)AudioEngine.GameSampleRate - recording.Seconds, 0, 0.03);
        }

        Assert.Equal(
            expected.Order(StringComparer.Ordinal),
            Directory.EnumerateFiles(folder.Path, "*", SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(folder.Path, f).Replace('\\', '/')).Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// Checks the header of a file from <see cref="WavWriter"/> and returns its values.
    /// </summary>
    private static short[] ReadWav(string folder, string name, int channels, int rate)
    {
        byte[] file = File.ReadAllBytes(Path.Combine(folder, name));
        Assert.Equal(file.Length - 8, BitConverter.ToInt32(file, 4));
        Assert.Equal((channels, rate), (BitConverter.ToInt16(file, 22), BitConverter.ToInt32(file, 24)));
        return MemoryMarshal.Cast<byte, short>(file.AsSpan(44, BitConverter.ToInt32(file, 40))).ToArray();
    }
}
