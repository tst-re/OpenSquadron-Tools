using System.Buffers.Binary;
using OpenSquadron.Core.Formats.Snd;
using OpenSquadron.Core.Tests.Audio;

namespace OpenSquadron.Core.Tests.Formats.Snd;

/// <summary>
/// The song records and effects of <c>proj_SND</c>, valid and damaged.
/// </summary>
public class SndProjectTests
{
    [Fact]
    public void Song_records_of_song_groups_are_read() => Assert.Equal(
        [new SndSongRecord(SoundSample.GroupId, SoundSample.SongId)],
        SndProject.ReadSongRecords(SoundSample.Project()));

    [Fact]
    public void Effects_of_effect_groups_are_read_in_stored_order() => Assert.Equal(
        [
            new SndEffect(36, SoundSample.EndlessEffect, 4, 8, 50, 127, 64, 60),
            new SndEffect(36, SoundSample.DecayingEffect, 3, 8, 50, 127, 64, 60),
            new SndEffect(36, SoundSample.HeldEffect, 1, 8, 50, 127, 64, 60),
            new SndEffect(36, SoundSample.ShortEffect, 2, 8, 50, 127, 64, 60),
        ],
        SndProject.ReadEffects(SoundSample.Project()));

    [Fact]
    public void Effects_beyond_the_file_are_rejected()
    {
        // The table is followed by the 4 bytes that end the chain: 4 effects fit, 5 do not.
        byte[] project = SoundSample.Project();
        Assert.Equal(SoundSample.EffectTableOffset, project.Length - 4 - (4 * 12) - 4);
        foreach (ushort count in (ushort[])[5, ushort.MaxValue])
        {
            BinaryPrimitives.WriteUInt16LittleEndian(project.AsSpan(SoundSample.EffectTableOffset), count);
            Assert.Throws<InvalidDataException>(() => SndProject.ReadEffects(project));
        }
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void Damaged_offset_of_the_effect_table_is_rejected(int value)
    {
        byte[] project = SoundSample.Project();
        BinaryPrimitives.WriteInt32LittleEndian(project.AsSpan(0xD4 + 0x1C), value);

        Assert.Throws<InvalidDataException>(() => SndProject.ReadEffects(project));
    }

    [Fact]
    public void Groups_that_share_their_effects_are_rejected_before_they_fill_the_memory()
    {
        // Effect groups of 32 bytes that all name one table with an effect for each of them.
        const int groups = 100;
        var project = new byte[(32 * groups) + 4 + (12 * groups) + 4];
        for (int i = 0; i < groups; ++i)
        {
            Span<byte> group = project.AsSpan(32 * i);
            BinaryPrimitives.WriteInt32LittleEndian(group, i < groups - 1 ? 32 : project.Length - 4 - (32 * i));
            BinaryPrimitives.WriteUInt16LittleEndian(group[6..], 1);
            BinaryPrimitives.WriteInt32LittleEndian(group[0x1C..], (32 * (groups - i)) - 8);
        }

        BinaryPrimitives.WriteUInt16LittleEndian(project.AsSpan(32 * groups), groups);
        BinaryPrimitives.WriteInt32LittleEndian(project.AsSpan(project.Length - 4), -1);

        InvalidDataException e = Assert.Throws<InvalidDataException>(() => SndProject.ReadEffects(project));
        Assert.Contains("more effects than fit", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_truncation_is_rejected()
    {
        byte[] project = SoundSample.Project();
        for (int length = 0; length < project.Length; ++length)
        {
            Assert.Throws<InvalidDataException>(() => SndProject.ReadSongRecords(project.AsSpan(0, length)));
            Assert.Throws<InvalidDataException>(() => SndProject.ReadEffects(project.AsSpan(0, length)));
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
