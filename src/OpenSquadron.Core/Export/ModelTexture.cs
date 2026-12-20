using OpenSquadron.Core.Imaging;

namespace OpenSquadron.Core.Export;

/// <summary>
/// A texture of an exported model.
/// </summary>
public sealed class ModelTexture
{
    /// <summary>
    /// Gets the file name of the image: the HMT texture name made safe for a file name, with <c>.png</c>.
    /// </summary>
    public required string FileName { get; init; }

    /// <summary>
    /// Gets the decoded pixels of the first level.
    /// </summary>
    public required RgbaImage Image { get; init; }

    /// <summary>
    /// Gets a value indicating whether U repeats; false = clamped to the edge.
    /// </summary>
    public required bool RepeatU { get; init; }

    /// <summary>
    /// Gets a value indicating whether V repeats; false = clamped to the edge.
    /// </summary>
    public required bool RepeatV { get; init; }
}
