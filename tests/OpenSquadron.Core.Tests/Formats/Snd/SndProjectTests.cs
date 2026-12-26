using System.Buffers.Binary;
using OpenSquadron.Core.Formats.Snd;
using OpenSquadron.Core.Tests.Audio;

namespace OpenSquadron.Core.Tests.Formats.Snd;

/// <summary>
/// The song records of <c>proj_SND</c>, valid and damaged.
/// </summary>
public class SndProjectTests
{
    [Fact]
    public void Song_records_of_song_groups_are_read() => Assert.Equal(
        [new SndSongRecord(SoundSample.GroupId, SoundSample.SongId)],
        SndProject.ReadSongRecords(SoundSample.Project()));

    [Fact]
    public void Every_truncation_is_rejected()
    {
        byte[] project = SoundSample.Project();
        for (int length = 0; length < project.Length; ++length)
        {
            Assert.Throws<InvalidDataException>(() => SndProject.ReadSongRecords(project.AsSpan(0, length)));
        }
    }

    [Fact]
    public void Groups_that_share_their_songs_are_rejected_before_they_fill_the_memory()
    {
        // Many group records, 32 bytes apart, that all name the song records of the sample behind them. The offset at
        // 0x24 lies in the next record, as its id and its type 0 (a song group).
        const int groups = 100;
        byte[] sample = SoundSample.Project();
        var project = new byte[(32 * groups) + sample.Length];
        sample.CopyTo(project, 32 * groups);
        for (int i = 0; i < groups; ++i)
        {
            Span<byte> group = project.AsSpan(32 * i);
            BinaryPrimitives.WriteInt32LittleEndian(group, 32);
            BinaryPrimitives.WriteInt32LittleEndian(group[0x24..], (32 * (groups - i)) + 0x44);
        }

        InvalidDataException e = Assert.Throws<InvalidDataException>(() => SndProject.ReadSongRecords(project));
        Assert.Contains("more songs than fit", e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, 0)] // a chain that stays in place
    [InlineData(0, 31)]
    [InlineData(0, -2)]
    [InlineData(0, int.MaxValue)]
    [InlineData(0x24, -1)] // song records
    [InlineData(0x24, int.MaxValue)]
    public void Damaged_offset_is_rejected(int field, int value)
    {
        byte[] project = SoundSample.Project();
        BinaryPrimitives.WriteInt32LittleEndian(project.AsSpan(field), value);

        Assert.Throws<InvalidDataException>(() => SndProject.ReadSongRecords(project));
    }
}
