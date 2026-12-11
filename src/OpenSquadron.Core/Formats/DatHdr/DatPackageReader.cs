namespace OpenSquadron.Core.Formats.DatHdr;

/// <summary>
/// Rebuilds the tree of one package from its directory entries and the data they point to.
/// </summary>
internal ref struct DatPackageReader(string packageName, ReadOnlySpan<byte> body, List<DatRecord> records, int dataEnd)
{
    private readonly ReadOnlySpan<byte> body = body;
    private int index;

    public int Cursor { get; private set; } = DatArchive.HeaderSize;

    public void ReadLevel(List<DatNode> level, int count)
    {
        int end = index + count;
        while (index < end)
        {
            DatRecord record = records[index];
            var node = new DatNode
            {
                Name = record.Name,
                Flags = (DatEntryAttributes)record.Flags,
                ReservedD = record.ReservedD,
                UncompressedSize = record.Uncompressed,
            };
            level.Add(node);
            node.PadBefore = TakeGap(record.Offset, record.Name);
            index++;

            if (record.IsDirectory)
            {
                int span = record.Subtree / DatArchive.RecordSize;
                if (record.Subtree % DatArchive.RecordSize != 0 || span < 1 || index - 1 + span > end)
                {
                    throw new InvalidDataException($"Package '{packageName}': directory '{record.Name}' has a bad span.");
                }

                ReadLevel(node.Children, span - 1);
                long dirEnd = (long)record.Offset + record.Size;
                if (record.Size < 0 || dirEnd < Cursor || dirEnd > dataEnd)
                {
                    throw new NotSupportedException(
                        $"Package '{packageName}': directory '{record.Name}' range does not cover its files.");
                }

                node.PadEnd = TakeGap((int)dirEnd, record.Name);
            }
            else
            {
                bool useUncompressed = (record.Flags & (byte)DatEntryAttributes.UseUncompressedSize) != 0;
                int length = useUncompressed ? record.Uncompressed : record.Size;
                if (useUncompressed)
                {
                    node.DataSizeField = record.Size;
                }

                if (length < 0 || (long)record.Offset + length > dataEnd || record.Subtree != 0)
                {
                    throw new InvalidDataException($"Package '{packageName}': file '{record.Name}' is outside the data.");
                }

                node.Data = body.Slice(record.Offset, length).ToArray();
                int aligned = (int)DatArchive.Align((long)record.Offset + length);
                if (aligned > dataEnd || body[(record.Offset + length)..aligned].ContainsAnyExcept((byte)0))
                {
                    throw new NotSupportedException(
                        $"Package '{packageName}': alignment bytes after file '{record.Name}' are not zero.");
                }

                Cursor = aligned;
            }
        }
    }

    private byte[]? TakeGap(int target, string name)
    {
        if (target < Cursor)
        {
            throw new NotSupportedException($"Package '{packageName}': data of '{name}' overlaps the previous data.");
        }

        if (target > dataEnd)
        {
            throw new InvalidDataException($"Package '{packageName}': data of '{name}' is outside the package.");
        }

        byte[]? gap = target > Cursor ? body[Cursor..target].ToArray() : null;
        Cursor = target;
        return gap;
    }
}
