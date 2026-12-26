namespace OpenSquadron.Cli;

/// <summary>
/// A song of <see cref="AudioSource"/>.
/// </summary>
/// <param name="Name">Name of the song file without <c>_SNG</c>.</param>
/// <param name="Id">Song id, or <see langword="null"/> when the game has no song with this name.</param>
/// <param name="GroupId">Id of its song group, or <see langword="null"/> when no group has the song.</param>
/// <param name="Data">Content of the song file.</param>
internal sealed record AudioSong(string Name, int? Id, int? GroupId, byte[] Data)
{
    /// <summary>
    /// Gets the reason why the song cannot be played, or <see langword="null"/> when it can.
    /// </summary>
    public string? Problem =>
        Id is null ? "the game has no song with this name"
        : GroupId is null ? $"proj_SND has no song {Id}"
        : null;
}
