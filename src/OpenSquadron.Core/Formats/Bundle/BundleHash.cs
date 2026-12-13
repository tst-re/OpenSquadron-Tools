namespace OpenSquadron.Core.Formats.Bundle;

/// <summary>
/// The name hash of the bundle directory, as computed by the engine's bundle layer.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/bundle.md#name-hash"/>
public static class BundleHash
{
    private const uint RollingStart = 0xABCD;
    private const uint RollingFactor = 37;

    /// <summary>
    /// Computes the hash of a full path.
    /// </summary>
    /// <param name="path">The path, one byte per character (Latin-1).</param>
    /// <param name="hashMode">The directory header's <c>hashMode</c>: 0 = sum, any other value = rolling hash.</param>
    /// <returns>The 32-bit hash.</returns>
    /// <remarks>
    /// Characters <c>a</c>-<c>z</c> are upper-cased first. Characters above 0x7F count as negative values, as the
    /// engine reads them as signed <c>char</c>.
    /// </remarks>
    public static uint Compute(string path, byte hashMode)
    {
        uint hash = (uint)path.Length;
        uint rolling = RollingStart;
        foreach (char c in path)
        {
            uint value = (uint)(int)(sbyte)(byte)(c is >= 'a' and <= 'z' ? c - ('a' - 'A') : c);
            if (hashMode == 0)
            {
                hash += value;
            }
            else
            {
                rolling = (rolling * RollingFactor) + value;
                hash ^= rolling;
            }
        }

        return hash;
    }

    /// <summary>
    /// Gets the hash table slot of a hash.
    /// </summary>
    /// <param name="hash">A hash from <see cref="Compute"/>.</param>
    /// <param name="slotCount">The number of slots, a power of two up to 0x10000.</param>
    /// <returns>The slot, <c>hash &amp; (slotCount - 1)</c>.</returns>
    public static int Slot(uint hash, int slotCount) => (int)(hash & (uint)(slotCount - 1));
}
