using OpenSquadron.Core.Text;

namespace OpenSquadron.Core.Formats.Clami.Syntax;

/// <summary>
/// A parsed CLAMI script: the code as the game compiles it, with its included files, its tokens and its statements.
/// </summary>
/// <remarks>
/// The nodes hold no comments and blanks; <see cref="Tokens"/> has the comments, and <see cref="Code"/> everything.
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md"/>
public sealed class ClamiSyntaxTree
{
    /// <summary>
    /// Gets the preprocessed code, which the offsets of tokens and nodes refer to.
    /// </summary>
    public required ReadOnlyMemory<byte> Code { get; init; }

    /// <summary>
    /// Gets all tokens in order, comments included.
    /// </summary>
    public required IReadOnlyList<ClamiSyntaxToken> Tokens { get; init; }

    /// <summary>
    /// Gets the statements at the top level of the script, in order.
    /// </summary>
    public required IReadOnlyList<ClamiStatement> Statements { get; init; }

    /// <summary>
    /// Returns the text of a token.
    /// </summary>
    /// <param name="token">A token of this tree.</param>
    /// <returns>The text as written.</returns>
    public string TextOf(ClamiSyntaxToken token) =>
        Windows1252.Decode(Code.Span.Slice(token.Token.Start, token.Token.Length));
}
