namespace OpenSquadron.Core.Audio;

/// <summary>
/// The <c>smpl</c> chunk of a WAV file: how a sampler plays the sound.
/// </summary>
/// <param name="RootKey">The MIDI key that plays the sound at its own rate.</param>
/// <param name="LoopStart">First frame of the loop.</param>
/// <param name="LoopLength">Number of frames in the loop; 0 = no loop.</param>
public sealed record WavSampler(int RootKey, int LoopStart, int LoopLength);
