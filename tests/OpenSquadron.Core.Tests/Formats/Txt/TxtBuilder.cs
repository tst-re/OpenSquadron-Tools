using System.Buffers.Binary;
using System.Text;

namespace OpenSquadron.Core.Tests.Formats.Txt;

/// <summary>
/// Builds synthetic TXT resources by the format document, independently of the code under test.
/// </summary>
internal sealed class TxtBuilder
{
    private readonly List<string[]> languages = [];

    /// <summary>
    /// Gets a value indicating whether each string is encrypted on its own (SAY table).
    /// </summary>
    public bool IsSay { get; init; }

    /// <summary>
    /// Gets the pad byte after an odd-length string of a SAY table, as stored before encryption.
    /// </summary>
    public byte SayPad { get; init; } = 0x5A;

    /// <summary>
    /// Gets the bytes left over after the last string of every block, before encryption.
    /// </summary>
    public byte[] Leftover { get; init; } = [];

    /// <summary>
    /// Gets the stored value of the header slots after the end of the last block.
    /// </summary>
    public int UnusedOffset { get; init; }

    /// <summary>
    /// Adds a language block; every block has the same number of strings.
    /// </summary>
    public TxtBuilder Add(params string[] strings)
    {
        languages.Add(strings);
        return this;
    }

    /// <summary>
    /// Encrypts a run: each byte XOR the previous encrypted byte, 0xF5 before the first.
    /// </summary>
    public static void Encrypt(Span<byte> run)
    {
        byte previous = 0xF5;
        for (int i = 0; i < run.Length; i++)
        {
            run[i] ^= previous;
            previous = run[i];
        }
    }

    public byte[] Build()
    {
        var blocks = languages.Select(BuildBlock).ToList();
        var bytes = new byte[28 + blocks.Sum(b => b.Length)];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes, (ushort)languages.Count);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(2), (ushort)languages[0].Length);
        int offset = 28;
        for (int slot = 0; slot < 6; slot++)
        {
            int value = slot <= blocks.Count ? offset : UnusedOffset;
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4 + (4 * slot)), value);
            if (slot < blocks.Count)
            {
                blocks[slot].CopyTo(bytes, offset);
                offset += blocks[slot].Length;
            }
        }

        return bytes;
    }

    private byte[] BuildBlock(string[] strings)
    {
        int table = 2 * strings.Length;
        var block = new List<byte>(new byte[table]);
        var starts = new List<int>();
        for (int i = 0; i < strings.Length; i++)
        {
            starts.Add(block.Count);
            BinaryPrimitives.WriteUInt16LittleEndian(CollectionsSpan(block, 2 * i), (ushort)block.Count);
            byte[] text = Encoding.Latin1.GetBytes(strings[i]);
            block.AddRange(text);
            block.Add(0);
            if ((text.Length + 1) % 2 == 1)
            {
                block.Add(IsSay ? SayPad : (byte)'*');
            }
        }

        block.AddRange(Leftover);
        byte[] bytes = [.. block];
        if (IsSay)
        {
            for (int i = 0; i < starts.Count; i++)
            {
                int end = i + 1 < starts.Count ? starts[i + 1] : bytes.Length;
                Encrypt(bytes.AsSpan(starts[i], end - starts[i]));
            }
        }
        else
        {
            Encrypt(bytes.AsSpan(table));
        }

        return bytes;
    }

    private static Span<byte> CollectionsSpan(List<byte> list, int offset) =>
        System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list)[offset..];
}
