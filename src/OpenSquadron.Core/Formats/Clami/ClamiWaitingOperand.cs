namespace OpenSquadron.Core.Formats.Clami;

/// <summary>
/// An operand on the stack of <see cref="ClamiExpressionModel"/> (<c>struct script_operand</c> in
/// <c>src/libs/insane/clami/script/include/script/types.h</c>).
/// </summary>
/// <param name="Scope">The number of open parentheses the operand belongs to.</param>
/// <param name="IsPlaceholder">Whether it is the 0 that the engine puts before a prefix operator.</param>
/// <param name="IsVariable">Whether it is a variable or element, and not the result of an operator.</param>
internal readonly record struct ClamiWaitingOperand(int Scope, bool IsPlaceholder, bool IsVariable);
