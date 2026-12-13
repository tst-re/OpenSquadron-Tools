using System.Text;

namespace OpenSquadron.Core.Binary;

/// <summary>
/// Text in fixed-size fields of the game's files: single-byte characters ended by a NUL.
/// </summary>
public static class FixedText
{
    /// <summary>
    /// Reads the text before the first NUL of <paramref name="field"/>, one character per byte (Latin-1).
    /// </summary>
    /// <param name="field">The whole field.</param>
    /// <param name="what">The field, for the error message.</param>
    /// <param name="length">The number of bytes before the NUL.</param>
    /// <returns>The text.</returns>
    /// <exception cref="InvalidDataException">The field has no NUL.</exception>
    public static string ReadNulTerminated(ReadOnlySpan<byte> field, string what, out int length)
    {
        length = field.IndexOf((byte)0);
        if (length < 0)
        {
            throw new InvalidDataException($"{what} is not NUL-terminated.");
        }

        return Encoding.Latin1.GetString(field[..length]);
    }
}
