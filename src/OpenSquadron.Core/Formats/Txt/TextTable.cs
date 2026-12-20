using OpenSquadron.Core.Binary;
using OpenSquadron.Core.Text;

namespace OpenSquadron.Core.Formats.Txt;

/// <summary>
/// A TXT resource: the game's texts in up to five languages (<c>front_TXT</c>, <c>game_TXT</c>, <c>voice_TXT</c>).
/// The C type of the header is <c>struct text_resource_header</c> in
/// <c>src/libs/roguepc/main/text/include/text/resource.h</c>.
/// </summary>
/// <remarks>
/// The model keeps every byte the format stores: pad bytes, the bytes left over at the end of a block and the
/// header slots after the last block are kept decrypted, so <see cref="Write"/> gives the bytes that
/// <see cref="Read"/> was given. Only <see cref="SetText"/> changes the layout, by the rules of the original files.
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/txt.md"/>
public sealed class TextTable
{
    /// <summary>
    /// The size of the header.
    /// </summary>
    public const int HeaderSize = 28;

    /// <summary>
    /// The most language blocks the header can describe.
    /// </summary>
    public const int MaxLanguages = 5;

    /// <summary>
    /// The size of the game's buffer for a decoded SAY entry, NUL included.
    /// </summary>
    public const int SayBufferSize = 384;

    /// <summary>
    /// The decrypted value of a pad byte in a string table.
    /// </summary>
    public const byte StringPad = (byte)'*';

    private const int OffsetSlots = MaxLanguages + 1;

    private TextTable(bool isSay, int stringCount)
    {
        IsSay = isSay;
        StringCount = stringCount;
    }

    /// <summary>
    /// Gets a value indicating whether this is a SAY table, whose strings are encrypted one by one, rather than a
    /// string table encrypted as one run per block.
    /// </summary>
    public bool IsSay { get; }

    /// <summary>
    /// Gets the number of strings in each block.
    /// </summary>
    public int StringCount { get; }

    /// <summary>
    /// Gets the language blocks, in language order; each holds <see cref="StringCount"/> strings.
    /// </summary>
    public List<IReadOnlyList<TextString>> Blocks { get; } = [];

    /// <summary>
    /// Gets the stored values of the header's offset slots after the end of the last block, which the game does
    /// not read.
    /// </summary>
    public int[] UnusedOffsets { get; private set; } = [];

    /// <summary>
    /// Reads a TXT resource.
    /// </summary>
    /// <param name="data">The resource.</param>
    /// <param name="isSay">True for a SAY table (<c>voice_TXT</c>); the file does not say which kind it is.</param>
    /// <param name="source">The resource's name, for error messages.</param>
    /// <returns>The table.</returns>
    /// <exception cref="InvalidDataException">The resource breaks the format's constraints.</exception>
    /// <exception cref="NotSupportedException">The resource is valid, but laid out in a way <see cref="Write"/>
    /// cannot reproduce: gaps or another order of the blocks or strings.</exception>
    public static TextTable Read(ReadOnlySpan<byte> data, bool isSay, string source)
    {
        var reader = new SpanReader(data, source);
        int languageCount = reader.ReadUInt16LittleEndian("language count");
        int stringCount = reader.ReadUInt16LittleEndian("string count");
        var offsets = new int[OffsetSlots];
        for (int i = 0; i < OffsetSlots; i++)
        {
            offsets[i] = reader.ReadInt32LittleEndian("language offsets");
        }

        if (languageCount is < 1 or > MaxLanguages)
        {
            throw new InvalidDataException($"{source}: language count {languageCount} is not 1 to {MaxLanguages}.");
        }

        for (int i = 0; i <= languageCount; i++)
        {
            if (offsets[i] < HeaderSize || offsets[i] > data.Length || (i > 0 && offsets[i] < offsets[i - 1]))
            {
                throw new InvalidDataException(
                    $"{source}: offset {offsets[i]} of block {i} is outside the file or out of order.");
            }
        }

        if (offsets[0] != HeaderSize)
        {
            throw new NotSupportedException($"{source}: the first block starts at {offsets[0]}, not after the header.");
        }

        if (offsets[languageCount] != data.Length)
        {
            throw new NotSupportedException(
                $"{source}: {data.Length - offsets[languageCount]} bytes follow the last block.");
        }

        var table = new TextTable(isSay, stringCount) { UnusedOffsets = offsets[(languageCount + 1)..] };
        for (int i = 0; i < languageCount; i++)
        {
            ReadOnlySpan<byte> block = reader.Slice(offsets[i], offsets[i + 1] - offsets[i], $"block {i}");
            table.Blocks.Add(ReadBlock(block, stringCount, isSay, $"{source} block {i}"));
        }

        return table;
    }

    /// <summary>
    /// Writes the table.
    /// </summary>
    /// <returns>The resource.</returns>
    /// <exception cref="InvalidDataException">The table does not fit the format: a string with a NUL, a string
    /// offset past 65535, a SAY entry longer than the game's buffer, or a block count or size out of range.</exception>
    public byte[] Write()
    {
        if (Blocks.Count is < 1 or > MaxLanguages || UnusedOffsets.Length != MaxLanguages - Blocks.Count)
        {
            throw new InvalidDataException($"A TXT table has 1 to {MaxLanguages} blocks; this one has {Blocks.Count}.");
        }

        var blocks = new List<byte[]>();
        for (int i = 0; i < Blocks.Count; i++)
        {
            blocks.Add(WriteBlock(Blocks[i], $"block {i}"));
        }

        var bytes = new byte[checked(HeaderSize + blocks.Sum(b => b.Length))];
        var writer = new SpanWriter(bytes);
        writer.WriteUInt16LittleEndian((ushort)Blocks.Count);
        writer.WriteUInt16LittleEndian((ushort)StringCount);
        int offset = HeaderSize;
        writer.WriteInt32LittleEndian(offset);
        foreach (byte[] block in blocks)
        {
            offset += block.Length;
            writer.WriteInt32LittleEndian(offset);
        }

        foreach (int unused in UnusedOffsets)
        {
            writer.WriteInt32LittleEndian(unused);
        }

        foreach (byte[] block in blocks)
        {
            writer.WriteBytes(block);
        }

        return bytes;
    }

    /// <summary>
    /// Replaces the text of a string. An unchanged text keeps the stored bytes; a changed one gets the pad byte the
    /// original files use, and loses the bytes left over after the last string of a block.
    /// </summary>
    /// <param name="block">The block (language) index.</param>
    /// <param name="index">The string index.</param>
    /// <param name="text">The new text, without a NUL.</param>
    /// <returns>True when the text changed.</returns>
    public bool SetText(int block, int index, byte[] text)
    {
        TextString target = Blocks[block][index];
        if (target.Text.AsSpan().SequenceEqual(text))
        {
            return false;
        }

        target.Text = text;
        target.Tail = (text.Length + 1) % 2 == 0 ? [] : [IsSay ? (byte)0 : StringPad];
        return true;
    }

    private static List<TextString> ReadBlock(ReadOnlySpan<byte> block, int stringCount, bool isSay, string source)
    {
        int tableSize = 2 * stringCount;
        var reader = new SpanReader(block, source);
        if (block.Length < tableSize)
        {
            throw new InvalidDataException($"{source}: {block.Length} bytes cannot hold {stringCount} string offsets.");
        }

        var offsets = new int[stringCount];
        for (int i = 0; i < stringCount; i++)
        {
            offsets[i] = reader.ReadUInt16LittleEndian("string offset");
            if (offsets[i] < tableSize || offsets[i] >= block.Length)
            {
                throw new InvalidDataException($"{source}: string {i} at offset {offsets[i]} is outside the block.");
            }
        }

        if (stringCount == 0 && block.Length > 0)
        {
            throw new NotSupportedException($"{source}: {block.Length} bytes in a block without strings.");
        }

        if (stringCount > 0 && offsets[0] != tableSize)
        {
            throw new NotSupportedException($"{source}: string 0 does not follow the offset table.");
        }

        byte[] text = isSay ? [] : TextCipher.DecryptChain(block[tableSize..]);
        var strings = new List<TextString>(stringCount);
        for (int i = 0; i < stringCount; i++)
        {
            int end = i + 1 < stringCount ? offsets[i + 1] : block.Length;
            if (end <= offsets[i])
            {
                throw new NotSupportedException($"{source}: string {i + 1} is not stored after string {i}.");
            }

            byte[] plain = isSay
                ? TextCipher.DecryptChain(block[offsets[i]..end])
                : text[(offsets[i] - tableSize)..(end - tableSize)];
            int nul = Array.IndexOf(plain, (byte)0);
            if (nul < 0)
            {
                throw new InvalidDataException($"{source}: string {i} has no NUL inside the block.");
            }

            strings.Add(new TextString { Text = plain[..nul], Tail = plain[(nul + 1)..] });
        }

        return strings;
    }

    private byte[] WriteBlock(IReadOnlyList<TextString> strings, string what)
    {
        if (strings.Count != StringCount)
        {
            throw new InvalidDataException($"{what} has {strings.Count} strings, not {StringCount}.");
        }

        int tableSize = 2 * StringCount;
        var bytes = new byte[checked(tableSize + strings.Sum(s => s.StoredLength))];
        var writer = new SpanWriter(bytes);
        int offset = tableSize;
        for (int i = 0; i < strings.Count; i++)
        {
            TextString s = strings[i];
            if (offset > ushort.MaxValue)
            {
                throw new InvalidDataException($"{what}: string {i} would start at {offset}, past 65535.");
            }

            if (s.Text.Contains((byte)0))
            {
                throw new InvalidDataException($"{what}: string {i} contains a NUL.");
            }

            if (IsSay && s.Text.Length + 1 > SayBufferSize)
            {
                throw new InvalidDataException(
                    $"{what}: SAY entry {i} has {s.Text.Length} bytes; the game shows at most {SayBufferSize - 1}.");
            }

            writer.WriteUInt16LittleEndian((ushort)offset);
            offset += s.StoredLength;
        }

        var plain = new byte[bytes.Length - tableSize];
        int at = 0;
        foreach (TextString s in strings)
        {
            s.Text.CopyTo(plain, at);
            s.Tail.CopyTo(plain, at + s.Text.Length + 1);
            if (IsSay)
            {
                TextCipher.EncryptChain(plain.AsSpan(at, s.StoredLength)).CopyTo(plain, at);
            }

            at += s.StoredLength;
        }

        writer.WriteBytes(IsSay ? plain : TextCipher.EncryptChain(plain));
        return bytes;
    }
}
