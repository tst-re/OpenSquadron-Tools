namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// Goes through the nodes of a syntax tree.
/// </summary>
internal static class ClamiNodes
{
    /// <summary>
    /// Gets the nodes below a node, in the order of the text: the nodes directly below it, and for a chain of binary
    /// operators such as <c>a + b + c</c> all its operands, so that a long chain needs no deep recursion.
    /// </summary>
    /// <param name="node">The node.</param>
    public static IEnumerable<ClamiNode> ChildrenOf(ClamiNode node) => node switch
    {
        ClamiAssignment n => [n.Target, n.Value],
        ClamiBinary n => OperandsOf(n),
        ClamiBlock n => n.Statements,
        ClamiCall n => n.Arguments,
        ClamiConditional n => [n.Condition, n.WhenTrue, n.WhenFalse],
        ClamiDeclaration n => n.Procedure is null ? n.Variables : [.. n.Variables, n.Procedure],
        ClamiDo n => [n.Body, n.Condition],
        ClamiElement n => [n.Index],
        ClamiExpressionStatement n => [n.Expression],
        ClamiFor n => [.. n.Initializers, .. n.Conditions, .. n.Steps, n.Body],
        ClamiIf n => n.Else is null ? [n.Condition, n.Then] : [n.Condition, n.Then, n.Else],
        ClamiParenthesized n => [n.Inner],
        ClamiPostfix n => [n.Operand],
        ClamiPrefix n => [n.Operand],
        ClamiProcedure n => [.. n.Parameters, n.Body],
        ClamiReturn n => [n.Value],
        ClamiVariable n => n.Size is null ? n.Initializers : [n.Size, .. n.Initializers],
        ClamiWhile n => [n.Condition, n.Body],
        _ => [],
    };

    private static List<ClamiNode> OperandsOf(ClamiBinary binary)
    {
        var operands = new List<ClamiNode>();
        ClamiExpression left = binary;
        while (left is ClamiBinary chain)
        {
            operands.Add(chain.Right);
            left = chain.Left;
        }

        operands.Add(left);
        operands.Reverse();
        return operands;
    }
}
