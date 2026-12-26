using OpenSquadron.Core.Audio;

namespace OpenSquadron.Core.Tests.Audio;

/// <summary>
/// The names and ids of the songs.
/// </summary>
public class SongTableTests
{
    [Fact]
    public void Every_song_has_its_own_id()
    {
        Assert.Equal(97, SongTable.Songs.Count);
        Assert.Equal(Enumerable.Range(0, 98).Except([23]), SongTable.Songs.Values.Order());
    }

    [Theory]
    [InlineData("title", 2)]
    [InlineData("TITLE", 2)]
    [InlineData("c2l5_spc01", 29)]
    [InlineData("unknown", null)]
    public void Name_gives_the_id(string name, int? id) => Assert.Equal(id, SongTable.FindId(name));
}
