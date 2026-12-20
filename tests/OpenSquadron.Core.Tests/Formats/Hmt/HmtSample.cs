using System.Buffers.Binary;
using System.Text;

namespace OpenSquadron.Core.Tests.Formats.Hmt;

/// <summary>
/// A synthetic HMT file built by the format document, independently of the code under test: two materials (the
/// first textured), one 4 x 4 texture with a 16-color palette, and 64 spare bytes at the end.
/// </summary>
internal static class HmtSample
{
    public const int Material0 = 8;
    public const int Material1 = 8 + 36;
    public const int TextureSection = 80;
    public const int Texture0 = 84;
    public const int Name = 136;
    public const int Palette = 152;
    public const int Pixels = 200;
    public const int Spare = 208;
    public const int Size = 272;

    public static byte[] Build()
    {
        var hmt = new byte[Size];
        Put16(hmt, 0, 2);
        Put32(hmt, 4, TextureSection);

        Put16(hmt, Material0, 1);
        Put16(hmt, Material0 + 2, 0);
        BinaryPrimitives.WriteSingleLittleEndian(hmt.AsSpan(Material0 + 0x04), 0.5f);
        BinaryPrimitives.WriteSingleLittleEndian(hmt.AsSpan(Material0 + 0x08), 1.0f);
        hmt[Material0 + 0x10] = 10;
        PutText(hmt, Material0 + 0x14, "metal");
        Put16(hmt, Material1, 2);
        Put16(hmt, Material1 + 2, 7);
        PutText(hmt, Material1 + 0x14, "plain");

        Put16(hmt, TextureSection, 1);
        Put32(hmt, Texture0 + 0x00, Pixels);
        Put32(hmt, Texture0 + 0x20, Palette);
        Put32(hmt, Texture0 + 0x24, Name);
        Put16(hmt, Texture0 + 0x28, 4);
        Put16(hmt, Texture0 + 0x2A, 4);
        hmt[Texture0 + 0x2C] = 1;
        hmt[Texture0 + 0x2D] = 1;
        Put16(hmt, Texture0 + 0x2E, 0x0300);
        hmt[Texture0 + 0x30] = 9;
        hmt[Texture0 + 0x31] = 8;
        hmt[Texture0 + 0x32] = 7;
        hmt[Texture0 + 0x33] = 6;
        PutText(hmt, Name, "hull");

        // Palette entry i is (16 i, 16 i + 1, 16 i + 2); the pixels count up from index 0.
        for (int i = 0; i < 16; ++i)
        {
            hmt[Palette + (3 * i)] = (byte)(16 * i);
            hmt[Palette + (3 * i) + 1] = (byte)((16 * i) + 1);
            hmt[Palette + (3 * i) + 2] = (byte)((16 * i) + 2);
        }

        for (int i = 0; i < 8; ++i)
        {
            hmt[Pixels + i] = (byte)((2 * i) << 4 | ((2 * i) + 1));
        }

        return hmt;
    }

    public static void Put16(byte[] data, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(offset), (ushort)value);

    public static void Put32(byte[] data, int offset, long value) =>
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(offset), (uint)value);

    public static void PutText(byte[] data, int offset, string text) =>
        Encoding.ASCII.GetBytes(text).CopyTo(data, offset);
}
