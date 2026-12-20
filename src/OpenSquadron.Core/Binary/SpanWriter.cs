using System.Buffers.Binary;

namespace OpenSquadron.Core.Binary;

/// <summary>
/// Writes fixed-layout binary data into a span, front to back, with a bounds check on every write.
/// </summary>
/// <remarks>
/// The counterpart of <see cref="SpanReader"/>. A write past the end throws <see cref="InvalidOperationException"/>:
/// the caller sizes the span from the data it writes, so running out of room is a bug, not damaged input.
/// </remarks>
public ref struct SpanWriter
{
    private readonly Span<byte> data;
    private int position;

    /// <summary>
    /// Creates a writer at the start of <paramref name="buffer"/>.
    /// </summary>
    /// <param name="buffer">The bytes to write into.</param>
    public SpanWriter(Span<byte> buffer)
    {
        data = buffer;
    }

    /// <summary>
    /// Gets the offset of the next write.
    /// </summary>
    public readonly int Position => position;

    /// <summary>
    /// Writes <paramref name="bytes"/>.
    /// </summary>
    /// <param name="bytes">The bytes to copy.</param>
    /// <exception cref="InvalidOperationException">Fewer than <c>bytes.Length</c> bytes remain.</exception>
    public void WriteBytes(ReadOnlySpan<byte> bytes) => bytes.CopyTo(Take(bytes.Length));

    /// <summary>
    /// Writes one byte.
    /// </summary>
    /// <param name="value">The byte.</param>
    /// <exception cref="InvalidOperationException">No byte remains.</exception>
    public void WriteByte(byte value) => Take(1)[0] = value;

    /// <summary>
    /// Writes a little-endian 16-bit unsigned value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <exception cref="InvalidOperationException">Fewer than 2 bytes remain.</exception>
    public void WriteUInt16LittleEndian(ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(Take(2), value);

    /// <summary>
    /// Writes a little-endian 32-bit signed value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <exception cref="InvalidOperationException">Fewer than 4 bytes remain.</exception>
    public void WriteInt32LittleEndian(int value) => BinaryPrimitives.WriteInt32LittleEndian(Take(4), value);

    private Span<byte> Take(int count)
    {
        if (count > data.Length - position)
        {
            throw new InvalidOperationException(
                $"Write of {count} bytes at offset {position} does not fit the buffer ({data.Length} bytes).");
        }

        Span<byte> bytes = data.Slice(position, count);
        position += count;
        return bytes;
    }
}
