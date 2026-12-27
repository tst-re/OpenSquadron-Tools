namespace OpenSquadron.Core.Formats.Clami.Origins;

/// <summary>
/// Which value of a symbol is followed.
/// </summary>
internal enum ClamiFlowMode
{
    /// <summary>The value of a variable or array, or the result of a procedure.</summary>
    Value,

    /// <summary>What is in the memory the value points to.</summary>
    Pointee,

    /// <summary>What the scripts write into the memory the value points to.</summary>
    Written,
}
