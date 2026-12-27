namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// The kind of a <see cref="ClamiWaitingOperator"/>.
/// </summary>
internal enum ClamiOperatorKind
{
    /// <summary>An operator that is not part of a conditional expression.</summary>
    Other,

    /// <summary>An <c>&amp;</c> between two operands that the engine reads as a prefix operator.</summary>
    Address,

    /// <summary>The <c>?</c> of a conditional expression.</summary>
    Question,

    /// <summary>The <c>:</c> of a conditional expression.</summary>
    Colon,
}
