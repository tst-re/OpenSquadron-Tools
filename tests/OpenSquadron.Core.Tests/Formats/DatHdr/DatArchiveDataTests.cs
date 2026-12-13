using OpenSquadron.Core.Formats.DatHdr;

namespace OpenSquadron.Core.Tests.Formats.DatHdr;

/// <summary>
/// Data level: the player's <c>DATA.HDR</c> and <c>DATA.DAT</c> (see <see cref="GameData"/>).
/// </summary>
[Trait("Category", "Data")]
public class DatArchiveDataTests
{
    [Fact]
    public void Unpack_then_pack_gives_the_players_archive_byte_for_byte()
    {
        string data = GameData.GetPath("DATA", "OUT");
        byte[] hdr = File.ReadAllBytes(Path.Combine(data, "DATA.HDR"));
        byte[] dat = File.ReadAllBytes(Path.Combine(data, "DATA.DAT"));
        using var temp = new TempFolder();
        string unpacked = Path.Combine(temp.Path, "unpacked");

        DatFolder.Unpack(DatArchive.Read(hdr, dat), unpacked);
        (byte[] hdr2, byte[] dat2) = DatArchive.Write(DatFolder.Pack(unpacked));

        Assert.True(hdr.AsSpan().SequenceEqual(hdr2), "DATA.HDR differs after unpack and pack.");
        Assert.True(dat.AsSpan().SequenceEqual(dat2), "DATA.DAT differs after unpack and pack.");
    }
}