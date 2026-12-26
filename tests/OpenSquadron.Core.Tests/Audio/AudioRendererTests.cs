using OpenSquadron.Core.Audio;

namespace OpenSquadron.Core.Tests.Audio;

/// <summary>
/// The begin and the end of a rendered sound, on made-up values.
/// </summary>
public class AudioRendererTests
{
    [Fact]
    public void Fade_out_ends_at_0()
    {
        short[] values = [400, -400, 400, -400, 400, -400, 400, -400];

        AudioRenderer.FadeOut(values);

        Assert.Equal([300, -300, 200, -200, 100, -100, 0, 0], values);
    }

    [Fact]
    public void Silence_at_the_end_of_an_effect_is_cut() =>
        Assert.Equal([5, 5, 0, 0, 0, 3], AudioRenderer.EndAtZero([5, 5, 0, 0, 0, 3, 0, 0, 0, 0], 2));

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void Silent_effect_is_empty(int length) => Assert.Empty(AudioRenderer.EndAtZero(new short[length], 2));

    [Fact]
    public void Offset_at_the_end_of_an_effect_goes_to_0_in_one_more_block() => Assert.Equal(
        [900, 900, -40, 0, -30, 0, -20, 0, -10, 0, 0, 0], AudioRenderer.EndAtZero([900, 900, -40, 0], 4));

    [Fact]
    public void Speech_loses_the_silence_before_it_and_the_left_channel() =>
        Assert.Equal([2, 4, 0], AudioRenderer.TrimSpeech([0, 0, 0, 0, 1, 2, 3, 4, 0, 0, 0, 0], 2, 3, 0));

    [Fact]
    public void Quiet_begin_of_a_recording_stays() =>
        Assert.Equal([0, 4], AudioRenderer.TrimSpeech([0, 0, 0, 0, 3, 4], 1, 2, 0));

    [Fact]
    public void Sound_after_the_length_of_a_recording_stays() =>
        Assert.Equal([2, 0, 6], AudioRenderer.TrimSpeech([0, 0, 1, 2, 0, 0, 5, 6, 0, 0], 1, 1, 0));

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    public void Sound_in_the_silence_is_an_error(short left, short right)
    {
        InvalidDataException e = Assert.Throws<InvalidDataException>(
            () => AudioRenderer.TrimSpeech([0, 0, left, right, 3, 4], 2, 1, 7));

        Assert.Contains("recording 7", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Recording_shorter_than_the_silence_is_empty() =>
        Assert.Empty(AudioRenderer.TrimSpeech([0, 0], 3, 5, 0));
}
