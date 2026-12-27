namespace OpenSquadron.Core.Formats.Clami.Origins;

/// <summary>
/// What a builtin function does with the memory an argument points to.
/// </summary>
internal enum ClamiBuiltinEffect
{
    /// <summary>It does not change it.</summary>
    None,

    /// <summary>It writes a value of its own.</summary>
    Writes,

    /// <summary>It copies the text of the second argument there.</summary>
    Copies,
}
