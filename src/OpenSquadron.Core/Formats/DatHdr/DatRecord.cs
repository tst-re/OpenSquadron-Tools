using System.Buffers.Binary;

namespace OpenSquadron.Core.Formats.DatHdr;

/// <summary>
/// One 32-byte directory entry as stored (<c>struct gsys_resource_entry</c> in the engine).
/// </summary>
internal readonly record struct DatRecord(int Offset, int Size, int Uncompressed, byte Flags, byte ReservedD, ushort Subtree, string Name)
{
    public bool IsDirectory => (Flags & (byte)DatEntryAttributes.Directory) != 0;

    public static DatRecord Parse(ReadOnlySpan<byte> bytes, string packageName) => new(
        BinaryPrimitives.ReadInt32LittleEndian(bytes),
        BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]),
        BinaryPrimitives.ReadInt32LittleEndian(bytes[8..]),
        bytes[12],
        bytes[13],
        BinaryPrimitives.ReadUInt16LittleEndian(bytes[14..]),
        DatArchive.ReadName(bytes.Slice(16, DatArchive.NameSize), $"an entry of package '{packageName}'"));
}
