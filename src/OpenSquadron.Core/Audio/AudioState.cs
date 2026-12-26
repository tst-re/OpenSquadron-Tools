namespace OpenSquadron.Core.Audio;

/// <summary>
/// The state of the sound of an <see cref="AudioEngine"/> after the last block (<c>enum osqaudio_state</c> in
/// <c>src/api/osqaudio/include/osqaudio.h</c>).
/// </summary>
public enum AudioState
{
    /// <summary>
    /// Nothing sounds.
    /// </summary>
    Stopped = 0,

    /// <summary>
    /// The song, effect or recording plays.
    /// </summary>
    Playing = 1,

    /// <summary>
    /// It has ended or was stopped, and the rest fades out.
    /// </summary>
    Decaying = 2,
}
