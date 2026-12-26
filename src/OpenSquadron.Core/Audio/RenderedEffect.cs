namespace OpenSquadron.Core.Audio;

/// <summary>
/// A sound effect rendered by <see cref="AudioRenderer.RenderEffect"/>.
/// </summary>
/// <param name="Values">The sound in stereo, left value first.</param>
/// <param name="WasStopped"><see langword="true"/> when the effect still sounded at the time limit and was
/// stopped; <see langword="false"/> when it ended before.</param>
public sealed record RenderedEffect(ReadOnlyMemory<short> Values, bool WasStopped);
