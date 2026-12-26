using System.Buffers.Binary;
using OpenSquadron.Core.Binary;

namespace OpenSquadron.Core.Formats.Snd;

/// <summary>
/// Reads the audio groups <c>proj_SND</c> as far as the tools need them: which song group holds which song.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/snd.md#audio-groups-proj_snd">SND
/// format</seealso>
public static class SndProject
{
    private const string FileName = "proj_SND";
    private const int ChainEnd = -1;
    private const int ListEnd = 0xFFFF;
    private const int SongGroup = 0;

    /// <summary>
    /// The smallest record, that of an effect group. The engine refuses a chain with shorter steps.
    /// </summary>
    private const int MinRecordSize = 32;
    private const int GroupIdOffset = 4;
    private const int GroupTypeOffset = 6;
    private const int SongRecordsOffset = 0x24;

    /// <summary>
    /// The byte of a group record that its offsets count from.
    /// </summary>
    private const int OffsetBase = 8;
    private const int SongRecordSize = 132;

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
        long group = 0;
        while (true)
        {
            int next = BinaryPrimitives.ReadInt32LittleEndian(reader.Slice(group, 4, "nextOffset"));
            if (next == ChainEnd)
            {
                return records;
            }

            if (next < MinRecordSize)
            {
                throw new InvalidDataException(
                    $"{FileName}: the group record at offset {group} does not lead forward (nextOffset {next}).");
            }

            ReadOnlySpan<byte> header = reader.Slice(group, MinRecordSize, "group record");
            int groupId = BinaryPrimitives.ReadUInt16LittleEndian(header[GroupIdOffset..]);
            if (BinaryPrimitives.ReadUInt16LittleEndian(header[GroupTypeOffset..]) == SongGroup)
            {
                uint offset = BinaryPrimitives.ReadUInt32LittleEndian(
                    reader.Slice(group + SongRecordsOffset, 4, "songRecordsOffset"));
                AddSongs(reader, group + OffsetBase + offset, groupId, records);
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
}
