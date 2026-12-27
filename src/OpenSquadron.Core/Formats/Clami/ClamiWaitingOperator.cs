namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// An operator on the stack of <see cref="ClamiExpressionModel"/>.
/// </summary>
/// <param name="Offset">Where the operator is in the code.</param>
/// <param name="Text">The operator.</param>
/// <param name="Level">Its level, higher first.</param>
/// <param name="Kind">Whether it is part of a conditional expression.</param>
/// <param name="Conditional">The number of that conditional expression; 0 for another operator.</param>
internal sealed record ClamiWaitingOperator(
    int Offset, string Text, int Level, ClamiOperatorKind Kind, int Conditional);
