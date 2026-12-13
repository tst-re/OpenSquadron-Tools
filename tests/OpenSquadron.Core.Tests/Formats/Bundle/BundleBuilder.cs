using System.Buffers.Binary;
using System.Text;
using OpenSquadron.Core.Formats.Bundle;

namespace OpenSquadron.Core.Tests.Formats.Bundle;

/// <summary>
/// Builds synthetic <c>BUNDLE.nnn</c> files byte by byte, as the original files are laid out: entries sorted by hash
/// slot, data in the reverse order of the entries, no gaps.
/// </summary>
internal sealed class BundleBuilder
{
    /// <summary>Offset of the directory header in the file.</summary>
    public const int HeaderOffset = 0x10;

    public byte HashMode { get; init; } = 0x0C;

    public int SlotCount { get; init; } = 16;

    public byte XorKey { get; init; } = 0xAA;

    public bool WithData { get; init; } = true;

    public List<(string Name, byte[] Data)> Files { get; } = [];

    /// <summary>Gets the offset of the first entry in the file.</summary>
    public int EntriesOffset => HeaderOffset + BundleArchive.HeaderSize + (2 * SlotCount);

    public BundleBuilder Add(string name, params byte[] data)
    {
        Files.Add((name, data));
        return this;
    }

    /// <summary>Gets the files in the order of the entries in the built file.</summary>
    public List<(string Name, byte[] Data)> SortedFiles() =>
        [.. Files.OrderBy(f => BundleHash.Slot(BundleHash.Compute(f.Name, HashMode), SlotCount))];

    public byte[] Build()
    {
        List<(string Name, byte[] Data)> files = SortedFiles();
        int bnhdLength = BundleArchive.HeaderSize + (2 * SlotCount) + (BundleArchive.EntrySize * files.Count);
        int dataLength = files.Sum(f => f.Data.Length);
        int fileLength = 16 + bnhdLength + (WithData ? 8 + dataLength : 0);
        var bytes = new byte[fileLength];

        Encoding.ASCII.GetBytes("BUND").CopyTo(bytes, 0);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(4), (uint)(fileLength - 8));
        Encoding.ASCII.GetBytes("BNHD").CopyTo(bytes, 8);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(12), (uint)bnhdLength);

        Span<byte> header = bytes.AsSpan(HeaderOffset);
        header[0] = HashMode;
        BinaryPrimitives.WriteInt32LittleEndian(header[0x06..], SlotCount);
        BinaryPrimitives.WriteInt32LittleEndian(header[0x0A..], files.Count);
        header[0x0E] = XorKey;

        var table = new ushort[SlotCount];
        Array.Fill(table, (ushort)files.Count);
        for (int i = files.Count - 1; i >= 0; i--)
        {
            table[BundleHash.Slot(BundleHash.Compute(files[i].Name, HashMode), SlotCount)] = (ushort)i;
        }

        for (int slot = 0; slot < SlotCount; slot++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(header[(BundleArchive.HeaderSize + (2 * slot))..], table[slot]);
        }

        int dataOffset = dataLength;
        for (int i = 0; i < files.Count; i++)
        {
            Span<byte> entry = bytes.AsSpan(EntriesOffset + (BundleArchive.EntrySize * i), BundleArchive.EntrySize);
            byte[] name = Encoding.Latin1.GetBytes(files[i].Name);
            for (int c = 0; c <= name.Length; c++)
            {
                entry[c] = (byte)((c < name.Length ? name[c] : 0) ^ XorKey);
            }

            dataOffset -= files[i].Data.Length;
            BinaryPrimitives.WriteInt32LittleEndian(entry[0xC8..], files[i].Data.Length);
            BinaryPrimitives.WriteInt32LittleEndian(entry[0xCC..], dataOffset);
            if (WithData)
            {
                files[i].Data.CopyTo(bytes, 16 + bnhdLength + 8 + dataOffset);
            }
        }

        if (WithData)
        {
            Encoding.ASCII.GetBytes("BNDT").CopyTo(bytes, 16 + bnhdLength);
            BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(16 + bnhdLength + 4), (uint)dataLength);
        }

        return bytes;
    }
}
