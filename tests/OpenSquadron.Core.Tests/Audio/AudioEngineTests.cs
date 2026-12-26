using OpenSquadron.Core.Audio;
using OpenSquadron.Core.Formats.Snd;
using OpenSquadron.Core.Formats.Speech;
using OpenSquadron.Core.Interop;

namespace OpenSquadron.Core.Tests.Audio;

/// <summary>
/// <see cref="AudioEngine"/> and <see cref="AudioRenderer"/> with <c>osqaudio.dll</c> on the synthetic files of
/// <see cref="SoundSample"/>. Without the library all but the version check are skipped.
/// </summary>
[Collection(NativeAudio.Collection)]
public class AudioEngineTests
{
    [Theory]
    [InlineData(1, "Update and build OpenSquadron")]
    [InlineData(3, "Update the tools")]
    public void Other_version_is_an_error_that_names_both(uint version, string advice)
    {
        NativeLibraryException e = Assert.Throws<NativeLibraryException>(() => AudioEngine.CheckAbiVersion(version));

        Assert.Contains($"version {version}, these tools need 2", e.Message, StringComparison.Ordinal);
        Assert.Contains(advice, e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Song_is_the_rendered_blocks_with_the_last_one_faded()
    {
        using AudioEngine engine = OpenWithGroups();

        short[] song = AudioRenderer.RenderSong(engine, SoundSample.GroupId, SoundSample.SongId, SoundSample.Song());

        engine.StartSong(SoundSample.GroupId, SoundSample.SongId, SoundSample.Song(), loop: false);
        Assert.Equal(AudioState.Playing, engine.State);
        var expected = new short[song.Length];
        engine.Render(expected);
        Assert.Equal(AudioState.Stopped, engine.State);
        int last = song.Length - (engine.BlockFrames * AudioEngine.Channels);
        Assert.Equal(expected[..last], song[..last]);
        AudioRenderer.FadeOut(expected.AsSpan(last));
        Assert.Equal(expected, song);

        // One beat (384 ticks) at 120 beats per minute and one at 60: 1.5 s, then the decay.
        Assert.InRange((double)song.Length / AudioEngine.Channels / engine.SampleRate, 1.5, 1.6);
        Assert.True(song.Max() > 1000);
    }

    [Fact]
    public void Song_longer_than_the_limit_is_an_error()
    {
        using AudioEngine engine = OpenWithGroups();

        InvalidDataException e = Assert.Throws<InvalidDataException>(() => AudioRenderer.RenderSong(
            engine, SoundSample.GroupId, SoundSample.SongId, SoundSample.Song(), 1));

        Assert.Contains("more than 1 seconds", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Looped_song_plays_on()
    {
        using AudioEngine engine = OpenWithGroups();
        engine.StartSong(SoundSample.GroupId, SoundSample.SongId, SoundSample.Song(), loop: true);

        engine.Render(new short[250 * engine.BlockFrames * AudioEngine.Channels]);

        Assert.Equal(AudioState.Playing, engine.State);
    }

    [Fact]
    public void Effect_that_ends_is_not_stopped()
    {
        using AudioEngine engine = OpenWithGroups();

        RenderedEffect effect = AudioRenderer.RenderEffect(
            engine, SoundSample.EffectGroupId, SoundSample.ShortEffect);

        Assert.False(effect.WasStopped);
        Assert.InRange(Seconds(engine, effect.Values.Length), 0.08, 0.25);
        AssertBlocks(engine, SoundSample.ShortEffect, effect.Values.Span);
    }

    [Fact]
    public void Effect_that_plays_on_is_stopped_after_the_limit()
    {
        using AudioEngine engine = OpenWithGroups();

        RenderedEffect effect = AudioRenderer.RenderEffect(
            engine, SoundSample.EffectGroupId, SoundSample.HeldEffect, 1);

        Assert.True(effect.WasStopped);
        Assert.InRange(Seconds(engine, effect.Values.Length), 1, 1.2);
        AssertBlocks(engine, SoundSample.HeldEffect, effect.Values.Span[..(engine.SampleRate * AudioEngine.Channels)]);
    }

    /// <summary>
    /// The first effect decays at the limit, so one stop ends it. The second one decays after the first stop until the
    /// second one, 5 s later.
    /// </summary>
    [Theory]
    [InlineData(SoundSample.DecayingEffect, 1)]
    [InlineData(SoundSample.EndlessEffect, 6)]
    public void Decay_without_an_end_is_faded_out(int effectId, double seconds)
    {
        using AudioEngine engine = OpenWithGroups();

        RenderedEffect effect = AudioRenderer.RenderEffect(engine, SoundSample.EffectGroupId, effectId, 1);

        Assert.True(effect.WasStopped);
        Assert.InRange(Seconds(engine, effect.Values.Length), seconds, seconds + 0.2);
        Assert.Equal(AudioState.Stopped, engine.State);
    }

    [Fact]
    public void Effect_that_ends_at_the_limit_is_not_stopped()
    {
        using AudioEngine engine = OpenWithGroups();
        const int group = SoundSample.EffectGroupId;
        (short[] values, _) = AudioRenderer.RenderEffectBlocks(engine, group, SoundSample.ShortEffect, 100, 1);
        int blocks = values.Length / AudioEngine.Channels / engine.BlockFrames;

        Assert.False(AudioRenderer.RenderEffectBlocks(engine, group, SoundSample.ShortEffect, blocks, 1).WasStopped);
        Assert.True(AudioRenderer.RenderEffectBlocks(engine, group, SoundSample.ShortEffect, blocks - 1, 1).WasStopped);
    }

    [Fact]
    public void Stop_leads_to_the_end_and_does_nothing_without_a_sound()
    {
        using AudioEngine engine = OpenWithGroups();
        engine.Stop();
        Assert.Equal(AudioState.Stopped, engine.State);
        engine.StartEffect(SoundSample.EffectGroupId, SoundSample.HeldEffect);
        var block = new short[engine.BlockFrames * AudioEngine.Channels];
        engine.Render(block);
        Assert.Equal(AudioState.Playing, engine.State);

        engine.Stop();
        for (int i = 0; i < 10; ++i)
        {
            engine.Render(block);
        }

        Assert.Equal(AudioState.Stopped, engine.State);
    }

    [Theory]
    [InlineData(22050)]
    [InlineData(44100)]
    public void Speech_begins_with_its_first_value(int rate)
    {
        NativeAudio.Require();
        using AudioEngine engine = AudioEngine.Open(rate);
        byte[] bank = SoundSample.Speech();
        List<SpeechRecording> recordings = SpeechBank.Read(bank);

        Assert.Equal(recordings.Count, engine.LoadSpeech(bank));
        foreach (SpeechRecording recording in recordings)
        {
            short[] values = AudioRenderer.RenderSpeech(engine, recording);

            // The sound is there within the first values, and it lasts as long as the header says.
            Assert.Contains(values[..8], v => v != 0);
            Assert.InRange(values.Length - (recording.Seconds * rate), 0, rate / 200.0);

            engine.StartSpeech(recording.Index);
            int skipped = (recording.SampleRate == 8000 ? 3 : 6) * engine.BlockFrames;
            var blocks = new short[100 * engine.BlockFrames * AudioEngine.Channels];
            engine.Render(blocks);
            Assert.Equal(
                values,
                Enumerable.Range(skipped, values.Length).Select(i => blocks[(i * AudioEngine.Channels) + 1]));
        }
    }

    [Fact]
    public void Second_engine_is_an_error_until_the_first_is_disposed()
    {
        NativeAudio.Require();
        AudioEngine engine = AudioEngine.Open();
        try
        {
            Assert.Throws<InvalidOperationException>(() => AudioEngine.Open());
        }
        finally
        {
            engine.Dispose();
        }

        AudioEngine.Open().Dispose();
        engine.Dispose();
        Assert.Throws<ObjectDisposedException>(() => engine.State);
        Assert.Throws<ObjectDisposedException>(engine.Stop);
        Assert.Throws<ObjectDisposedException>(() => engine.StartEffect(36, 1));
        Assert.Throws<ObjectDisposedException>(() => engine.LoadSpeech(SoundSample.Speech()));
    }

    [Fact]
    public void Refused_file_is_named_with_its_problem()
    {
        using AudioEngine engine = OpenWithGroups();
        byte[] project = SoundSample.Project();
        byte[] pool = SoundSample.Pool();
        byte[] directory = SoundSample.Directory();
        byte[] data = SoundSample.Data();

        AssertRefused("proj_SND: ", () => engine.LoadGroups(project.AsSpan(0, 8), pool, directory, data));
        AssertRefused("pool_SND: ", () => engine.LoadGroups(project, pool.AsSpan(0, 8), directory, data));
        AssertRefused("sdir_SND: ", () => engine.LoadGroups(project, pool, directory.AsSpan(0, 24), data));
        AssertRefused("samp_SND: the file is empty", () => engine.LoadGroups(project, pool, directory, []));
        AssertRefused("speech: ", () => engine.LoadSpeech(SoundSample.Speech().AsSpan(0, 8)));
        AssertRefused("song 2 of group 1: ", () => engine.StartSong(1, 2, SoundSample.Song().AsSpan(0, 40), false));
        AssertRefused("song 3 of group 1: not in", () => engine.StartSong(1, 3, SoundSample.Song(), false));

        AssertRefused("effect 9 of group 36: not in", () => engine.StartEffect(36, 9));
        AssertRefused("effect 1 of group 35: not in", () => engine.StartEffect(35, 1));

        // The refused files changed nothing.
        engine.StartSong(1, 2, SoundSample.Song(), false);
    }

    [Fact]
    public void Wrong_use_is_an_error()
    {
        NativeAudio.Require();
        Assert.Throws<ArgumentOutOfRangeException>(() => AudioEngine.Open(48000));
        using AudioEngine engine = AudioEngine.Open();

        Assert.Throws<ArgumentException>(() => engine.Render(new short[2]));
        NativeLibraryException e = Assert.Throws<NativeLibraryException>(() => engine.StartSpeech(0));
        Assert.Contains("NotLoaded", e.Message, StringComparison.Ordinal);
        Assert.Throws<NativeLibraryException>(() => engine.StartEffect(36, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => AudioRenderer.RenderEffect(engine, 36, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => AudioRenderer.RenderEffect(engine, 36, 1, AudioRenderer.MaxEffectSeconds + 1));
        engine.LoadSpeech(SoundSample.Speech());
        Assert.Throws<InvalidDataException>(() => engine.StartSpeech(2));
        Assert.Throws<InvalidDataException>(() => engine.StartSpeech(-1));
    }

    [Fact]
    public void Engine_is_closed_after_an_exception()
    {
        NativeAudio.Require();
        Assert.Throws<InvalidDataException>(() =>
        {
            using AudioEngine engine = AudioEngine.Open();
            engine.LoadSpeech([1]);
        });

        AudioEngine.Open().Dispose();
    }

    /// <summary>
    /// The C# reader of the samples and the check of the library agree.
    /// </summary>
    [Theory]
    [InlineData(0, 100, 0, 100, 206, true)]
    [InlineData(0, 100, 0, 0, 200, true)] // the 11 values after the end are the padding
    [InlineData(2, 100, 0, 0, 200, false)]
    [InlineData(0, 100, 0, 0, 199, false)]
    [InlineData(0, 100, 10, 90, 200, true)]
    [InlineData(0, 100, 10, 91, 206, false)]
    [InlineData(0, 100, 0, 3, 230, false)]
    [InlineData(0, 100, 0, 4, 230, true)]
    [InlineData(0, 100, 0xFFFFFFFF, 4, 230, false)]
    [InlineData(0, 0, 0, 0, 206, false)]
    [InlineData(0xFFFFFFFE, 100, 0, 0, 206, false)]
    public void Reader_and_library_refuse_the_same_samples(
        uint offset, uint count, uint loopStart, uint loopLength, int dataSize, bool valid)
    {
        byte[] directory = SoundSample.Directory(offset, 22050, 60, count, loopStart, loopLength);
        var data = new byte[dataSize];

        Assert.Equal(valid, Record.Exception(() => SndSampleBank.Read(directory, data)) is null);

        NativeAudio.Require();
        using AudioEngine engine = AudioEngine.Open();
        Exception? refused = Record.Exception(
            () => engine.LoadGroups(SoundSample.Project(), SoundSample.Pool(), directory, data));
        Assert.Equal(valid, refused is null);
    }

    private static double Seconds(AudioEngine engine, int values) =>
        (double)values / AudioEngine.Channels / engine.SampleRate;

    /// <summary>
    /// Checks that an effect begins with the blocks of the library, apart from a last block that may bring it to 0.
    /// </summary>
    private static void AssertBlocks(AudioEngine engine, int effectId, ReadOnlySpan<short> values)
    {
        int blockValues = engine.BlockFrames * AudioEngine.Channels;
        var expected = new short[values.Length / blockValues * blockValues];
        engine.StartEffect(SoundSample.EffectGroupId, effectId);
        engine.Render(expected);
        int compared = Math.Max(blockValues, expected.Length - blockValues);
        Assert.Equal(expected.AsSpan(0, compared), values[..compared]);
        Assert.True(expected.Max() > 1000);
    }

    private static AudioEngine OpenWithGroups()
    {
        NativeAudio.Require();
        AudioEngine engine = AudioEngine.Open();
        engine.LoadGroups(
            SoundSample.Project(), SoundSample.Pool(), SoundSample.Directory(), SoundSample.Data());
        return engine;
    }

    private static void AssertRefused(string message, Action action) =>
        Assert.StartsWith(message, Assert.Throws<InvalidDataException>(action).Message, StringComparison.Ordinal);
}
