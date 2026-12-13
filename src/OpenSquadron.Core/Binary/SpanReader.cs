using System.Buffers.Binary;

namespace OpenSquadron.Core.Binary;

/// <summary>
/// Reads fixed-layout binary data from a span, front to back, with a bounds check on every read.
/// </summary>
/// <remarks>
/// A read past the end throws <see cref="InvalidDataException"/> naming the source and the field, so a reader of a
/// damaged file fails with a message instead of an <see cref="ArgumentOutOfRangeException"/>.
/// </remarks>
public ref struct SpanReader
{
    private readonly ReadOnlySpan<byte> _data;
    private readonly string _source;
    private int _position;

    /// <summary>
    /// Creates a reader at the start of <paramref name="data"/>.
    /// </summary>
    /// <param name="data">The bytes to read.</param>
    /// <param name="source">What the bytes are, for error messages, for example a file name.</param>
    public SpanReader(ReadOnlySpan<byte> data, string source)
    {
        _data = data;
        _source = source;
    }

    /// <summary>Gets the number of bytes in the data.</summary>
    public readonly int Length => _data.Length;

    /// <summary>Gets the number of bytes after <see cref="Position"/>.</summary>
    public readonly int Remaining => _data.Length - _position;

    /// <summary>
    /// Gets or sets the offset of the next read.
    /// </summary>
    /// <exception cref="InvalidDataException">The new offset is negative or past the end.</exception>
    public int Position
    {
        readonly get => _position;
        set
        {
            if (value < 0 || value > _data.Length)
            {
                throw new InvalidDataException(
                    $"{_source}: offset {value} is outside the data ({_data.Length} bytes).");
            }

            _position = value;
        }
    }

    /// <summary>
    /// Reads <paramref name="count"/> bytes.
    /// </summary>
    /// <param name="count">Number of bytes.</param>
    /// <param name="what">The field, for the error message.</param>
    /// <returns>A view of the bytes in the data.</returns>
    /// <exception cref="InvalidDataException">Fewer than <paramref name="count"/> bytes remain.</exception>
    public ReadOnlySpan<byte> ReadBytes(int count, string what)
    {
        ReadOnlySpan<byte> bytes = Slice(_position, count, what);
        _position += count;
        return bytes;
    }

    /// <summary>Reads one byte.</summary>
    /// <param name="what">The field, for the error message.</param>
    /// <returns>The byte.</returns>
    /// <exception cref="InvalidDataException">No byte remains.</exception>
    public byte ReadByte(string what) => ReadBytes(1, what)[0];

    /// <summary>Reads a little-endian 16-bit unsigned value.</summary>
    /// <param name="what">The field, for the error message.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidDataException">Fewer than 2 bytes remain.</exception>
    public ushort ReadUInt16LittleEndian(string what) => BinaryPrimitives.ReadUInt16LittleEndian(ReadBytes(2, what));

    /// <summary>Reads a little-endian 32-bit signed value.</summary>
    /// <param name="what">The field, for the error message.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidDataException">Fewer than 4 bytes remain.</exception>
    public int ReadInt32LittleEndian(string what) => BinaryPrimitives.ReadInt32LittleEndian(ReadBytes(4, what));

    /// <summary>Reads a big-endian 32-bit unsigned value.</summary>
    /// <param name="what">The field, for the error message.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidDataException">Fewer than 4 bytes remain.</exception>
    public uint ReadUInt32BigEndian(string what) => BinaryPrimitives.ReadUInt32BigEndian(ReadBytes(4, what));

    /// <summary>
    /// Gets <paramref name="length"/> bytes at <paramref name="offset"/> from the start, without moving
    /// <see cref="Position"/>.
    /// </summary>
    /// <param name="offset">Offset from the start of the data.</param>
    /// <param name="length">Number of bytes.</param>
    /// <param name="what">The field, for the error message.</param>
    /// <returns>A view of the bytes in the data.</returns>
    /// <exception cref="InvalidDataException">The range is negative or not inside the data.</exception>
    public readonly ReadOnlySpan<byte> Slice(long offset, long length, string what)
    {
        if (offset < 0 || length < 0 || offset + length > _data.Length)
        {
            throw new InvalidDataException(
                $"{_source}: {what} ({length} bytes at offset {offset}) is outside the data ({_data.Length} bytes).");
        }

        return _data.Slice((int)offset, (int)length);
    }
}
