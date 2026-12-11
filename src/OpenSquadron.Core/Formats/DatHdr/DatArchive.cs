using System.Buffers.Binary;
using System.Text;

namespace OpenSquadron.Core.Formats.DatHdr;

/// <summary>
/// Reads and writes the <c>DATA.HDR</c> / <c>DATA.DAT</c> pair. Layout: OpenSquadron <c>docs/formats/dat-hdr.md</c>.
/// </summary>
/// <remarks>
/// The writer places packages one after another, each file and the directory on a 16-byte boundary, as in the
/// original files. Bytes that do not follow that layout are kept in <see cref="DatNode.PadBefore"/> and
/// <see cref="DatNode.PadEnd"/>, so reading and writing back gives the same bytes.
/// </remarks>
public static class DatArchive
{
    internal const int RecordSize = 32;
    internal const int NameSize = 16;
    internal const int HeaderSize = 16;
    private const int Alignment = 16;

    /// <summary>
    /// Reads all packages.
    /// </summary>
    /// <param name="hdr">Contents of <c>DATA.HDR</c>.</param>
    /// <param name="dat">Contents of <c>DATA.DAT</c>.</param>
    /// <returns>The packages in dictionary order.</returns>
    /// <exception cref="InvalidDataException">The files are damaged: sizes, offsets or spans out of range.</exception>
    /// <exception cref="NotSupportedException">The files are valid but laid out in a way the writer cannot reproduce.</exception>
    public static List<DatPackage> Read(ReadOnlySpan<byte> hdr, ReadOnlySpan<byte> dat)
    {
        if (hdr.Length % RecordSize != 0)
        {
            throw new InvalidDataException($"DATA.HDR size {hdr.Length} is not a multiple of {RecordSize}.");
        }

        var packages = new List<DatPackage>();
        long expectedOffset = 0;
        for (int i = 0; i < hdr.Length / RecordSize; i++)
        {
            ReadOnlySpan<byte> record = hdr.Slice(i * RecordSize, RecordSize);
            var package = new DatPackage
            {
                Name = ReadName(record[..NameSize], $"package {i}"),
                Reserved =
                [
                    BinaryPrimitives.ReadInt32LittleEndian(record[0x10..]),
                    BinaryPrimitives.ReadInt32LittleEndian(record[0x14..]),
                    BinaryPrimitives.ReadInt32LittleEndian(record[0x18..]),
                ],
            };
            int offset = BinaryPrimitives.ReadInt32LittleEndian(record[0x1C..]);
            if (offset != expectedOffset)
            {
                throw new NotSupportedException(
                    $"Package '{package.Name}' starts at {offset}, not right after the previous one ({expectedOffset}).");
            }

            int length = ReadPackage(dat, offset, package);
            packages.Add(package);
            expectedOffset = (long)offset + length;
        }

        if (expectedOffset != dat.Length)
        {
            throw new NotSupportedException($"DATA.DAT has {dat.Length - expectedOffset} bytes after the last package.");
        }

        return packages;
    }

    /// <summary>
    /// Writes all packages.
    /// </summary>
    /// <param name="packages">The packages in dictionary order.</param>
    /// <returns>The contents of <c>DATA.HDR</c> and <c>DATA.DAT</c>.</returns>
    /// <exception cref="InvalidDataException">A name or size does not fit the format.</exception>
    public static (byte[] Hdr, byte[] Dat) Write(IReadOnlyList<DatPackage> packages)
    {
        var hdr = new byte[packages.Count * RecordSize];
        using var dat = new MemoryStream();
        for (int i = 0; i < packages.Count; i++)
        {
            DatPackage package = packages[i];
            Span<byte> record = hdr.AsSpan(i * RecordSize, RecordSize);
            WriteName(record[..NameSize], package.Name);
            BinaryPrimitives.WriteInt32LittleEndian(record[0x10..], package.Reserved[0]);
            BinaryPrimitives.WriteInt32LittleEndian(record[0x14..], package.Reserved[1]);
            BinaryPrimitives.WriteInt32LittleEndian(record[0x18..], package.Reserved[2]);
            BinaryPrimitives.WriteInt32LittleEndian(record[0x1C..], checked((int)dat.Position));

            byte[] bytes = WritePackage(package);
            dat.Write(bytes);
        }

        return (hdr, dat.ToArray());
    }

    private static int ReadPackage(ReadOnlySpan<byte> dat, int offset, DatPackage package)
    {
        if (offset < 0 || (long)offset + HeaderSize > dat.Length)
        {
            throw new InvalidDataException($"Package '{package.Name}' header at {offset} is outside DATA.DAT.");
        }

        ReadOnlySpan<byte> body = dat[offset..];
        int dataStart = BinaryPrimitives.ReadInt32LittleEndian(body);
        uint directorySize = BinaryPrimitives.ReadUInt32LittleEndian(body[4..]);
        package.DirectorySizeBit31 = (directorySize & 0x80000000u) != 0;
        int directoryLength = (int)(directorySize & 0x7FFFFFFFu);
        package.HeaderPad = body[8..HeaderSize].ToArray();

        if (directoryLength % RecordSize != 0)
        {
            throw new InvalidDataException($"Package '{package.Name}': directory size {directoryLength} is not a multiple of {RecordSize}.");
        }

        if (dataStart < HeaderSize || (long)dataStart + directoryLength > body.Length)
        {
            throw new InvalidDataException($"Package '{package.Name}': directory at {dataStart} is outside DATA.DAT.");
        }

        var records = new List<DatRecord>();
        for (int at = dataStart; at < dataStart + directoryLength; at += RecordSize)
        {
            records.Add(DatRecord.Parse(body.Slice(at, RecordSize), package.Name));
        }

        var reader = new DatPackageReader(package.Name, body, records, dataStart);
        reader.ReadLevel(package.Entries, records.Count);
        if (reader.Cursor != dataStart)
        {
            throw new NotSupportedException(
                $"Package '{package.Name}': directory at {dataStart}, expected right after the data ({reader.Cursor}).");
        }

        return dataStart + directoryLength;
    }

    private static byte[] WritePackage(DatPackage package)
    {
        using var body = new MemoryStream();
        body.Write(new byte[8]);
        if (package.HeaderPad.Length != 8)
        {
            throw new InvalidDataException($"Package '{package.Name}': header pad must be 8 bytes.");
        }

        body.Write(package.HeaderPad);
        var records = new List<byte[]>();
        WriteLevel(body, package.Entries, records, package.Name);

        int dataStart = checked((int)body.Position);
        foreach (byte[] record in records)
        {
            body.Write(record);
        }

        byte[] bytes = body.ToArray();
        uint directorySize = checked((uint)(records.Count * RecordSize));
        if (package.DirectorySizeBit31)
        {
            directorySize |= 0x80000000u;
        }

        BinaryPrimitives.WriteInt32LittleEndian(bytes, dataStart);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(4), directorySize);
        return bytes;
    }

    private static void WriteLevel(MemoryStream body, List<DatNode> nodes, List<byte[]> records, string packageName)
    {
        foreach (DatNode node in nodes)
        {
            int index = records.Count;
            records.Add(new byte[RecordSize]);
            if (node.PadBefore is not null)
            {
                body.Write(node.PadBefore);
            }

            int start = checked((int)body.Position);
            int size;
            int uncompressed = node.UncompressedSize;
            ushort subtree = 0;
            if (node.IsDirectory)
            {
                WriteLevel(body, node.Children, records, packageName);
                if (node.PadEnd is not null)
                {
                    body.Write(node.PadEnd);
                }

                size = checked((int)body.Position) - start;
                int spanBytes = node.Span * RecordSize;
                if (spanBytes > ushort.MaxValue)
                {
                    throw new InvalidDataException($"Package '{packageName}': directory '{node.Name}' has too many entries.");
                }

                subtree = (ushort)spanBytes;
            }
            else
            {
                byte[] data = node.Data ?? [];
                body.Write(data);
                if ((node.Flags & DatEntryAttributes.UseUncompressedSize) != 0)
                {
                    uncompressed = data.Length;
                    size = node.DataSizeField ?? data.Length;
                }
                else
                {
                    size = data.Length;
                }

                long aligned = Align(body.Position);
                body.Write(new byte[aligned - body.Position]);
            }

            byte[] record = records[index];
            BinaryPrimitives.WriteInt32LittleEndian(record, start);
            BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(4), size);
            BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(8), uncompressed);
            record[12] = (byte)node.Flags;
            record[13] = node.ReservedD;
            BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(14), subtree);
            WriteName(record.AsSpan(16, NameSize), node.Name);
        }
    }

    internal static long Align(long value) => (value + Alignment - 1) & ~(long)(Alignment - 1);

    internal static string ReadName(ReadOnlySpan<byte> field, string what)
    {
        int length = field.IndexOf((byte)0);
        if (length < 0)
        {
            throw new InvalidDataException($"Name of {what} is not NUL-terminated.");
        }

        if (field[length..].ContainsAnyExcept((byte)0))
        {
            throw new NotSupportedException($"Name of {what} has bytes after its NUL.");
        }

        return Encoding.Latin1.GetString(field[..length]);
    }

    private static void WriteName(Span<byte> field, string name)
    {
        byte[] bytes = Encoding.Latin1.GetBytes(name);
        if (bytes.Length >= NameSize || name.Contains('/') || name.Length == 0)
        {
            throw new InvalidDataException($"Name '{name}' must have 1 to {NameSize - 1} characters and no '/'.");
        }

        field.Clear();
        bytes.CopyTo(field);
    }
}
