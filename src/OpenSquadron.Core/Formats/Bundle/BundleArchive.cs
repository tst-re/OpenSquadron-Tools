using System.Buffers.Binary;
using System.Text;
using OpenSquadron.Core.Binary;

namespace OpenSquadron.Core.Formats.Bundle;

/// <summary>
/// A <c>BUNDLE.nnn</c> file: the directory header, the hash table and the entries with their data.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/bundle.md"/>
public sealed class BundleArchive
{
    /// <summary>Size of the directory header at the start of the <c>BNHD</c> payload.</summary>
    public const int HeaderSize = 0x22;

    /// <summary>Size of one directory entry.</summary>
    public const int EntrySize = 252;

    /// <summary>The largest slot count: the engine masks hashes to 16 bits.</summary>
    public const int MaxSlotCount = 0x10000;

    /// <summary>The largest entry count: a hash table slot holds a 16-bit entry index.</summary>
    public const int MaxEntryCount = 0xFFFF;

    /// <summary>Size of <see cref="Reserved01"/>.</summary>
    public const int Reserved01Size = 5;

    /// <summary>Size of <see cref="Reserved0F"/>.</summary>
    public const int Reserved0FSize = 19;

    private const uint BundId = 0x42554E44; // "BUND"
    private const uint BnhdId = 0x424E4844; // "BNHD"
    private const uint BndtId = 0x424E4454; // "BNDT"
    private const int ChunkHeaderSize = 8;
    private const int PrologueSize = 2 * ChunkHeaderSize;

    /// <summary>Gets or sets the variant: with file data or directory only.</summary>
    public BundleKind Kind { get; set; }

    /// <summary>Gets or sets the hash selector (<c>hashMode</c>): 0 = sum, any other value = rolling hash.</summary>
    public byte HashMode { get; set; }

    /// <summary>Gets or sets the reserved bytes at header offset 0x01 (<c>reserved_01</c>), never read.</summary>
    public byte[] Reserved01 { get; set; } = new byte[Reserved01Size];

    /// <summary>Gets or sets the number of hash table slots, a power of two up to <see cref="MaxSlotCount"/>.</summary>
    public int SlotCount { get; set; }

    /// <summary>Gets or sets the key of the name obfuscation (<c>xorKey</c>).</summary>
    public byte XorKey { get; set; }

    /// <summary>Gets or sets the reserved bytes at header offset 0x0F (<c>reserved_0F</c>), never read.</summary>
    public byte[] Reserved0F { get; set; } = new byte[Reserved0FSize];

    /// <summary>
    /// Gets or sets the hash table as stored: for each slot, the index of the first entry in it, or the entry count.
    /// </summary>
    public ushort[] HashTable { get; set; } = [];

    /// <summary>Gets the entries in directory order.</summary>
    public List<BundleEntry> Entries { get; } = [];

    /// <summary>
    /// Reads a bundle file.
    /// </summary>
    /// <param name="file">The whole file.</param>
    /// <param name="source">What the bytes are, for error messages, for example the file name.</param>
    /// <returns>The bundle; in a data bundle every entry has its <see cref="BundleEntry.Data"/>.</returns>
    /// <exception cref="InvalidDataException">
    /// The file is not a bundle or is damaged: a chunk id or length, a count, a name, the hash table or a data range
    /// breaks the format's constraints.
    /// </exception>
    public static BundleArchive Read(ReadOnlySpan<byte> file, string source)
    {
        var reader = new SpanReader(file, source);
        if (file.Length < 4 || reader.ReadUInt32BigEndian("BUND id") != BundId)
        {
            throw new InvalidDataException($"{source}: not a bundle (no BUND id at the start).");
        }

        uint bundLength = reader.ReadUInt32BigEndian("BUND length");
        if (bundLength != (uint)(file.Length - ChunkHeaderSize))
        {
            throw new InvalidDataException(
                $"{source}: BUND length {bundLength} does not match the file size {file.Length} - 8.");
        }

        if (reader.ReadUInt32BigEndian("BNHD id") != BnhdId)
        {
            throw new InvalidDataException($"{source}: no BNHD chunk after the BUND header.");
        }

        uint bnhdLength = reader.ReadUInt32BigEndian("BNHD length");
        if (bnhdLength < HeaderSize || bnhdLength > (uint)(file.Length - PrologueSize))
        {
            throw new InvalidDataException(
                $"{source}: BNHD length {bnhdLength} is outside 0x{HeaderSize:X} to the rest of the file.");
        }

        var bundle = new BundleArchive();
        int entryCount = bundle.ReadHeader(ref reader, source, (int)bnhdLength);
        bundle.HashTable = new ushort[bundle.SlotCount];
        for (int slot = 0; slot < bundle.SlotCount; slot++)
        {
            bundle.HashTable[slot] = reader.ReadUInt16LittleEndian("hash table");
        }

        for (int index = 0; index < entryCount; index++)
        {
            bundle.Entries.Add(bundle.ReadEntry(reader.ReadBytes(EntrySize, "entry"), source, index));
        }

        bundle.ReadData(ref reader, source, (int)bnhdLength);
        return bundle;
    }

    /// <summary>
    /// Builds the hash table the original files have for the current entries: each slot holds the index of the first
    /// entry whose name hashes to it, or the entry count when none does.
    /// </summary>
    /// <returns>A new table of <see cref="SlotCount"/> values.</returns>
    public ushort[] BuildHashTable()
    {
        var table = new ushort[SlotCount];
        Array.Fill(table, (ushort)Entries.Count);
        for (int index = Entries.Count - 1; index >= 0; index--)
        {
            table[BundleHash.Slot(BundleHash.Compute(Entries[index].Name, HashMode), SlotCount)] = (ushort)index;
        }

        return table;
    }

    private int ReadHeader(ref SpanReader reader, string source, int bnhdLength)
    {
        HashMode = reader.ReadByte("hashMode");
        Reserved01 = reader.ReadBytes(Reserved01Size, "reserved_01").ToArray();
        SlotCount = reader.ReadInt32LittleEndian("slotCount");
        int entryCount = reader.ReadInt32LittleEndian("entryCount");
        XorKey = reader.ReadByte("xorKey");
        Reserved0F = reader.ReadBytes(Reserved0FSize, "reserved_0F").ToArray();

        if (SlotCount <= 0 || SlotCount > MaxSlotCount || (SlotCount & (SlotCount - 1)) != 0)
        {
            throw new InvalidDataException(
                $"{source}: slotCount {SlotCount} is not a power of two up to 0x{MaxSlotCount:X}.");
        }

        if (entryCount < 0 || entryCount > MaxEntryCount)
        {
            throw new InvalidDataException($"{source}: entryCount {entryCount} is outside 0 to 0x{MaxEntryCount:X}.");
        }

        long expected = HeaderSize + (2L * SlotCount) + ((long)EntrySize * entryCount);
        if (bnhdLength != expected)
        {
            throw new InvalidDataException(
                $"{source}: BNHD length {bnhdLength} does not match {SlotCount} slots and {entryCount} entries " +
                $"({expected}).");
        }

        return entryCount;
    }

    private BundleEntry ReadEntry(ReadOnlySpan<byte> bytes, string source, int index)
    {
        ReadOnlySpan<byte> field = bytes[..BundleEntry.NameFieldSize];
        int length = field.IndexOf(XorKey);
        if (length < 0)
        {
            throw new InvalidDataException($"{source}: name of entry {index} has no terminator.");
        }

        var decoded = new byte[length];
        for (int i = 0; i < length; i++)
        {
            decoded[i] = (byte)(field[i] ^ XorKey);
        }

        var entry = new BundleEntry
        {
            Name = Encoding.Latin1.GetString(decoded),
            NameTail = field[(length + 1)..].ToArray(),
            DataLength = BinaryPrimitives.ReadInt32LittleEndian(bytes[0xC8..]),
            DataOffset = BinaryPrimitives.ReadInt32LittleEndian(bytes[0xCC..]),
            ReservedD0 = bytes.Slice(0xD0, BundleEntry.ReservedD0Size).ToArray(),
        };
        if (entry.Name.Length == 0)
        {
            throw new InvalidDataException($"{source}: name of entry {index} is empty.");
        }

        int slot = BundleHash.Slot(BundleHash.Compute(entry.Name, HashMode), SlotCount);
        if (HashTable[slot] > index)
        {
            throw new InvalidDataException(
                $"{source}: entry {index} ('{entry.Name}') is in slot {slot}, " +
                $"which starts at entry {HashTable[slot]}; " +
                "the engine would not find it.");
        }

        if (entry.DataOffset < 0 || entry.DataLength < 0)
        {
            throw new InvalidDataException(
                $"{source}: entry {index} ('{entry.Name}') has a negative data offset or length.");
        }

        return entry;
    }

    private void ReadData(ref SpanReader reader, string source, int bnhdLength)
    {
        if (reader.Remaining == 0)
        {
            Kind = BundleKind.DirectoryOnly;
            return;
        }

        Kind = BundleKind.Data;
        if (reader.Remaining < ChunkHeaderSize || reader.ReadUInt32BigEndian("BNDT id") != BndtId)
        {
            throw new InvalidDataException($"{source}: no BNDT chunk after the directory.");
        }

        uint bndtLength = reader.ReadUInt32BigEndian("BNDT length");
        if (bndtLength != (uint)reader.Remaining)
        {
            throw new InvalidDataException(
                $"{source}: BNDT length {bndtLength} does not match the rest of the file ({reader.Remaining} bytes).");
        }

        long baseOffset = PrologueSize + bnhdLength + ChunkHeaderSize;
        for (int index = 0; index < Entries.Count; index++)
        {
            BundleEntry entry = Entries[index];
            entry.Data = reader.Slice(
                baseOffset + entry.DataOffset, entry.DataLength, $"data of entry {index} ('{entry.Name}')").ToArray();
        }
    }
}
