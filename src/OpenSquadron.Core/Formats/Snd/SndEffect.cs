namespace OpenSquadron.Core.Formats.Snd;

/// <summary>
/// A record of the effect table in <c>proj_SND</c> (<c>snd_SongPageRecord</c> in
/// <c>src/libs/engine/audio/snd/include/snd/snd_types.h</c>): how the game plays a sound effect.
/// </summary>
/// <param name="GroupId">Id of the effect group.</param>
/// <param name="EffectId">Id the game plays the effect by.</param>
/// <param name="ObjectId">Id of the macro or layer it plays, with the type in the top two bits.</param>
/// <param name="MaxVoices">Number of voices the object may use at the same time.</param>
/// <param name="Priority">Voice priority; a higher one can take the voice of a lower one.</param>
/// <param name="Volume">Default volume, 0 to 127.</param>
/// <param name="Pan">Default pan, 0 (left) to 127 (right), 64 = center.</param>
/// <param name="Key">Key the object is played with, 60 = middle C.</param>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/snd.md#effect-table">Effect
/// table</seealso>
public sealed record SndEffect(
    int GroupId, int EffectId, int ObjectId, int MaxVoices, int Priority, int Volume, int Pan, int Key);
