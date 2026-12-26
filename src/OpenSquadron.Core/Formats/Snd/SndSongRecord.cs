namespace OpenSquadron.Core.Formats.Snd;

/// <summary>
/// The ids of a song record in <c>proj_SND</c> (<c>snd_SongPageBlockRecord</c> in
/// <c>src/libs/engine/audio/snd/include/snd/snd_songpage.h</c>): what a program passes with a song file to play it.
/// </summary>
/// <param name="GroupId">Id of the song group with the instruments.</param>
/// <param name="SongId">Id of the song.</param>
public sealed record SndSongRecord(int GroupId, int SongId);
