using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using OpenSquadron.Core.Imaging;

namespace OpenSquadron.Core.Tests.Imaging;

/// <summary>
/// PNG files of <see cref="PngWriter"/>: structure, chunk CRCs and pixel data, read back with an independent
/// decoder written here.
/// </summary>
public class PngWriterTests
{
    private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static RgbaImage Sample()
    {
        var pixels = new byte[4 * 3 * 2];
        for (int i = 0; i < pixels.Length; ++i)
        {
            pixels[i] = (byte)(17 * i);
        }

        return new RgbaImage(3, 2, pixels);
    }

    // Bitwise CRC-32 (no table), independent of the writer's.
    private static uint Crc(ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFF;
        foreach (byte b in data)
        {
            crc ^= b;
            for (int k = 0; k < 8; ++k)
            {
                crc = (crc >> 1) ^ (0xEDB88320 & (uint)-(int)(crc & 1));
            }
        }

        return ~crc;
    }

    private static List<(string Type, byte[] Data)> Chunks(byte[] png)
    {
        Assert.Equal(Signature, png[..8]);
        var chunks = new List<(string, byte[])>();
        int at = 8;
        while (at < png.Length)
        {
            int length = (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(at));
            string type = Encoding.ASCII.GetString(png, at + 4, 4);
            byte[] data = png[(at + 8)..(at + 8 + length)];
            uint crc = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(at + 8 + length));
            Assert.Equal(Crc(png.AsSpan(at + 4, 4 + length)), crc);
            chunks.Add((type, data));
            at += 12 + length;
        }

        Assert.Equal(png.Length, at);
        return chunks;
    }

    [Fact]
    public void File_has_header_data_and_end_with_valid_crcs()
    {
        List<(string Type, byte[] Data)> chunks = Chunks(PngWriter.Write(Sample()));

        Assert.Equal(["IHDR", "IDAT", "IEND"], chunks.Select(c => c.Type));
        byte[] header = chunks[0].Data;
        Assert.Equal(3u, BinaryPrimitives.ReadUInt32BigEndian(header));
        Assert.Equal(2u, BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(4)));
        Assert.Equal(new byte[] { 8, 6, 0, 0, 0 }, header[8..]);
        Assert.Empty(chunks[2].Data);
    }

    [Fact]
    public void Data_is_each_row_after_filter_byte_zero()
    {
        RgbaImage image = Sample();
        byte[] idat = Chunks(PngWriter.Write(image))[1].Data;

        using var zlib = new ZLibStream(new MemoryStream(idat), CompressionMode.Decompress);
        using var raw = new MemoryStream();
        zlib.CopyTo(raw);

        byte[] expected = [0, .. image.Pixels[..12], 0, .. image.Pixels[12..]];
        Assert.Equal(expected, raw.ToArray());
    }

    [Fact]
    public void Image_checks_its_size()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RgbaImage(0, 1, []));
        Assert.Throws<ArgumentException>(() => new RgbaImage(2, 2, new byte[15]));
    }

    [Fact]
    public void Transparency_is_any_alpha_below_255()
    {
        var pixels = new byte[8];
        pixels[3] = 255;
        pixels[7] = 255;
        Assert.False(new RgbaImage(2, 1, pixels).HasTransparency());

        pixels[7] = 254;
        Assert.True(new RgbaImage(2, 1, pixels).HasTransparency());
    }
}
