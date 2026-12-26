using System.Buffers.Binary;
using OpenSquadron.Core.Binary;

namespace OpenSquadron.Core.Formats.Snd;

/// <summary>
/// Reads the audio groups <c>proj_SND</c> as far as the tools need them: the song records of the song groups and
/// the effect tables of the effect groups.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/snd.md#audio-groups-proj_snd">SND
/// format</seealso>
public static class SndProject
{
    private const string FileName = "proj_SND";
    private const int ChainEnd = -1;
    private const int ListEnd = 0xFFFF;
    private const int SongGroup = 0;
    private const int EffectGroup = 1;

    /// <summary>
    /// The smallest record, that of an effect group. The engine refuses a chain with shorter steps.
    /// </summary>
    private const int MinRecordSize = 32;
    private const int GroupIdOffset = 4;
    private const int GroupTypeOffset = 6;
    private const int EffectTableOffset = 0x1C;
    private const int SongRecordsOffset = 0x24;

    /// <summary>
    /// The byte of a group record that its offsets count from.
    /// </summary>
    private const int OffsetBase = 8;
    private const int SongRecordSize = 132;
    private const int EffectTableHeaderSize = 4;
    private const int EffectRecordSize = 12;

    /// <summary>
    /// Reads the song records of all song groups.
    /// </summary>
    /// <param name="project">Content of <c>proj_SND</c>.</param>
    /// <returns>The records, in stored order.</returns>
    /// <exception cref="InvalidDataException">The file is damaged.</exception>
    public static List<SndSongRecord> ReadSongRecords(ReadOnlySpan<byte> project)
    {
        var records = new List<SndSongRecord>();
        var reader = new SpanReader(project, FileName);
        foreach ((long group, int groupId) in ReadGroups(reader, SongGroup))
        {
            uint offset = BinaryPrimitives.ReadUInt32LittleEndian(
                reader.Slice(group + SongRecordsOffset, 4, "songRecordsOffset"));
            AddSongs(reader, group + OffsetBase + offset, groupId, records);
        }

        return records;
    }

    /// <summary>
    /// Reads the effect tables of all effect groups.
    /// </summary>
    /// <param name="project">Content of <c>proj_SND</c>.</param>
    /// <returns>The effects, in stored order.</returns>
    /// <exception cref="InvalidDataException">The file is damaged.</exception>
    public static List<SndEffect> ReadEffects(ReadOnlySpan<byte> project)
    {
        var effects = new List<SndEffect>();
        var reader = new SpanReader(project, FileName);
        foreach ((long group, int groupId) in ReadGroups(reader, EffectGroup))
        {
            uint offset = BinaryPrimitives.ReadUInt32LittleEndian(
                reader.Slice(group + EffectTableOffset, 4, "effectTableOffset"));
            AddEffects(reader, group + OffsetBase + offset, groupId, effects);
        }

        return effects;
    }

    /// <summary>
    /// Walks the chain of group records and returns the offset and the id of those with a type.
    /// </summary>
    private static List<(long Offset, int Id)> ReadGroups(SpanReader reader, int type)
    {
        var groups = new List<(long Offset, int Id)>();
        long group = 0;
        while (true)
        {
            int next = BinaryPrimitives.ReadInt32LittleEndian(reader.Slice(group, 4, "nextOffset"));
            if (next == ChainEnd)
            {
                return groups;
            }

            if (next < MinRecordSize)
            {
                throw new InvalidDataException(
                    $"{FileName}: the group record at offset {group} does not lead forward (nextOffset {next}).");
            }

            ReadOnlySpan<byte> header = reader.Slice(group, MinRecordSize, "group record");
            if (BinaryPrimitives.ReadUInt16LittleEndian(header[GroupTypeOffset..]) == type)
            {
                groups.Add((group, BinaryPrimitives.ReadUInt16LittleEndian(header[GroupIdOffset..])));
            }

            group += next;
        }
    }

    private static void AddSongs(SpanReader reader, long offset, int groupId, List<SndSongRecord> records)
    {
        while (true)
        {
            int songId = BinaryPrimitives.ReadUInt16LittleEndian(reader.Slice(offset, 2, "pageId"));
            if (songId == ListEnd)
            {
                return;
            }

            reader.Slice(offset, SongRecordSize, "song record");

            // Groups that share their songs would fill the memory in a damaged file.
            if (records.Count == reader.Length / SongRecordSize)
            {
                throw new InvalidDataException($"{FileName}: the groups hold more songs than fit in the file.");
            }

            records.Add(new SndSongRecord(groupId, songId));
            offset += SongRecordSize;
        }
    }

    private static void AddEffects(SpanReader reader, long offset, int groupId, List<SndEffect> effects)
    {
        int count = BinaryPrimitives.ReadUInt16LittleEndian(
            reader.Slice(offset, EffectTableHeaderSize, "effect table"));
        ReadOnlySpan<byte> table = reader.Slice(
            offset + EffectTableHeaderSize, count * EffectRecordSize, "effect table");

        // Groups that share their table would fill the memory in a damaged file.
        if (effects.Count + count > reader.Length / EffectRecordSize)
        {
            throw new InvalidDataException($"{FileName}: the groups hold more effects than fit in the file.");
        }

        for (; !table.IsEmpty; table = table[EffectRecordSize..])
        {
            effects.Add(new SndEffect(
                groupId, BinaryPrimitives.ReadUInt16LittleEndian(table),
                BinaryPrimitives.ReadUInt16LittleEndian(table[2..]), table[4], table[5], table[6], table[7],
                table[8]));
        }
    }
}
