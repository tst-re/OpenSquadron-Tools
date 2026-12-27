using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Clami.Syntax;
using OpenSquadron.Core.Formats.Slb;
using OpenSquadron.Core.Text;

namespace OpenSquadron.Core.Formats.Clami.Symbols;

/// <summary>
/// Finds the meaning of every name in the scripts of one view and its layers, by the scopes of the game.
/// </summary>
/// <remarks>
/// A name of a script is looked up among the builtin names, then from the innermost scope outward: the running
/// script or procedure call, the <c>static</c> names of the procedure, those of the script, the view, and the
/// <c>public</c> names. A local variable counts from its declaration on, in the order of the text; the order in
/// which statements run is not followed.
/// </remarks>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#scopes"/>
internal sealed class ClamiBinder
{
    private readonly SlbGameView view;
    private readonly ClamiNameTable publicNames;
    private readonly IReadOnlyDictionary<string, ClamiSymbolDraft> viewFiles;
    private readonly ClamiNameTable viewNames = new();
    private readonly Dictionary<string, ClamiSymbolDraft> objects = new(StringComparer.Ordinal);
    private readonly Dictionary<(ClamiSymbolKind, string), ClamiSymbolDraft> undeclared = [];
    private readonly List<ClamiSymbolDraft> drafts = [];

    // The script or procedure that is walked: its static names from the inside out, all its local variables, and the
    // names of those whose declaration has been passed.
    private ClamiSyntaxTree tree = null!;
    private List<ClamiNameTable> staticNames = [];
    private ClamiNameTable locals = new();
    private HashSet<string> declared = [];

    private ClamiBinder(
        SlbGameView view, ClamiNameTable publicNames, IReadOnlyDictionary<string, ClamiSymbolDraft> viewFiles)
    {
        this.view = view;
        this.publicNames = publicNames;
        this.viewFiles = viewFiles;
    }

    /// <summary>
    /// Adds the <c>public</c> names that the scripts of a view declare to <paramref name="names"/>.
    /// </summary>
    public static void CollectPublic(SlbGameView view, ClamiNameTable names)
    {
        foreach (ClamiSyntaxTree script in view.WithLayers.SelectMany(v => v.Scripts))
        {
            Collect(script.Statements, ClamiModifier.Public, ClamiScope.Public, names, true, true);
        }
    }

    /// <summary>
    /// Finds the symbols of a view.
    /// </summary>
    /// <param name="view">The view.</param>
    /// <param name="publicNames">The <c>public</c> names of all views; receives the usages in this view.</param>
    /// <param name="viewFiles">The views by entry name; receives the usages in this view.</param>
    /// <returns>The symbols that belong to this view, and the builtin and unknown names it uses.</returns>
    public static List<ClamiSymbolDraft> Bind(
        SlbGameView view, ClamiNameTable publicNames, IReadOnlyDictionary<string, ClamiSymbolDraft> viewFiles)
    {
        var binder = new ClamiBinder(view, publicNames, viewFiles);
        binder.BindView();
        return binder.drafts;
    }

    private void BindView()
    {
        foreach (SlbGameView layer in view.WithLayers)
        {
            foreach (SlbObject item in layer.Result.View?.Objects ?? [])
            {
                BindObject(item);
            }

            foreach (SlbReference reference in
                ((SlbReference?[])[layer.Result.View?.Underlay, layer.Result.View?.Overlay]).OfType<SlbReference>())
            {
                AddViewReference(reference, reference.Path);
            }
        }

        foreach (SlbObject item in view.WithLayers.SelectMany(v => v.Result.View?.Objects ?? []))
        {
            if (item.Texts.GetValueOrDefault("slaveName") is { Length: > 0 } slave &&
                objects.TryGetValue(slave, out ClamiSymbolDraft? target))
            {
                Add(target, ClamiUsageKind.Reference, item.Location, $"slaveName {slave}");
            }
        }

        List<ClamiSyntaxTree> scripts = [.. view.WithLayers.SelectMany(v => v.Scripts)];
        foreach (ClamiSyntaxTree script in scripts)
        {
            Collect(script.Statements, ClamiModifier.None, ClamiScope.View, viewNames, false, false);
        }

        drafts.AddRange(viewNames.Variables.Values);
        drafts.AddRange(viewNames.Procedures.Values);
        foreach (ClamiSyntaxTree script in scripts)
        {
            tree = script;
            BindBody(script.Statements, []);
        }
    }

    private void BindObject(SlbObject item)
    {
        if (item.Name.Length > 0)
        {
            if (!objects.TryGetValue(item.Name, out ClamiSymbolDraft? symbol))
            {
                symbol = new ClamiSymbolDraft(ClamiSymbolKind.ViewObject, ClamiScope.None, item.Name);
                objects[item.Name] = symbol;
                drafts.Add(symbol);
            }

            Add(symbol, ClamiUsageKind.Declaration, item.Location, $"OBJECT {item.Name}");
        }

        if (item.Texts.GetValueOrDefault("gotoFileName") is { Length: > 0 } fileName)
        {
            string basePath = item.Texts.GetValueOrDefault("gotoBasePath") ?? "";
            AddViewReference(new SlbReference(basePath, fileName, item.Location), $"gotoFileName {fileName}");
        }
    }

    /// <summary>
    /// Adds the variables and procedures that statements declare with one modifier.
    /// </summary>
    /// <param name="nodes">The statements.</param>
    /// <param name="modifier">The modifier.</param>
    /// <param name="scope">The scope the names belong to.</param>
    /// <param name="names">Receives the names.</param>
    /// <param name="nestedVariables">Whether variables in blocks count, not only those at the top level.</param>
    /// <param name="insideProcedures">Whether the bodies of procedures are searched too.</param>
    /// <param name="isTopLevel">Whether the statements are at the top level of the script.</param>
    private static void Collect(
        IEnumerable<ClamiNode> nodes,
        ClamiModifier modifier,
        ClamiScope scope,
        ClamiNameTable names,
        bool nestedVariables,
        bool insideProcedures,
        bool isTopLevel = true)
    {
        foreach (ClamiNode node in nodes)
        {
            if (node is ClamiDeclaration declaration && declaration.Modifier == modifier)
            {
                foreach (ClamiVariable variable in declaration.Variables.Where(_ => isTopLevel || nestedVariables))
                {
                    if (!names.Variables.TryGetValue(variable.Name, out ClamiSymbolDraft? symbol))
                    {
                        symbol = new ClamiSymbolDraft(ClamiSymbolKind.Variable, scope, variable.Name);
                        names.Variables[variable.Name] = symbol;
                    }

                    symbol.IsArray |= variable.Size is not null;
                }

                if (declaration.Procedure is ClamiProcedure procedure && scope != ClamiScope.Local)
                {
                    names.Procedures.TryAdd(
                        procedure.Name, new ClamiSymbolDraft(ClamiSymbolKind.Procedure, scope, procedure.Name));
                }
            }

            if (node is not ClamiProcedure || insideProcedures)
            {
                Collect(
                    ClamiNodes.ChildrenOf(node),
                    modifier,
                    scope,
                    names,
                    nestedVariables,
                    insideProcedures,
                    isTopLevel && node is ClamiDeclaration);
            }
        }
    }

    /// <summary>
    /// Adds the procedures without a modifier that the procedures among the statements define: the game gives them to
    /// the script or procedure around the outer one.
    /// </summary>
    private static void CollectInner(IEnumerable<ClamiNode> nodes, ClamiNameTable names)
    {
        foreach (ClamiNode node in nodes)
        {
            if (node is ClamiProcedure procedure)
            {
                Collect(
                    procedure.Body.Statements, ClamiModifier.None, ClamiScope.Static, names, false, false, false);
            }
            else
            {
                CollectInner(ClamiNodes.ChildrenOf(node), names);
            }
        }
    }

    /// <summary>
    /// Walks a script or the body of a procedure.
    /// </summary>
    private void BindBody(IReadOnlyList<ClamiStatement> statements, IReadOnlyList<ClamiParameter> parameters)
    {
        (List<ClamiNameTable> outerStatic, ClamiNameTable outerLocals, HashSet<string> outerDeclared) =
            (staticNames, locals, declared);
        bool isProcedure = staticNames.Count > 0;
        var ownStatic = new ClamiNameTable();
        Collect(statements, ClamiModifier.Static, ClamiScope.Static, ownStatic, true, false);
        CollectInner(statements, ownStatic);
        staticNames = [ownStatic, .. outerStatic];
        locals = new ClamiNameTable();
        declared = new HashSet<string>(StringComparer.Ordinal);
        foreach (ClamiParameter parameter in parameters)
        {
            if (!locals.Variables.TryGetValue(parameter.Name, out ClamiSymbolDraft? symbol))
            {
                symbol = new ClamiSymbolDraft(ClamiSymbolKind.Parameter, ClamiScope.Local, parameter.Name);
                locals.Variables[parameter.Name] = symbol;
            }

            declared.Add(parameter.Name);
            AddToken(symbol, ClamiUsageKind.Declaration, parameter.NameSpan);
        }

        // At the top level of a script only the variables in blocks are local.
        Collect(
            isProcedure ? statements : statements.Where(s => s is not ClamiDeclaration),
            ClamiModifier.None,
            ClamiScope.Local,
            locals,
            true,
            false);
        drafts.AddRange(ownStatic.Variables.Values);
        drafts.AddRange(ownStatic.Procedures.Values);
        drafts.AddRange(locals.Variables.Values);
        foreach (ClamiStatement statement in statements)
        {
            Walk(statement, !isProcedure);
        }

        (staticNames, locals, declared) = (outerStatic, outerLocals, outerDeclared);
    }

    private void Walk(ClamiNode node, bool isTopLevel = false)
    {
        switch (node)
        {
            case ClamiDeclaration declaration:
                WalkDeclaration(declaration, isTopLevel);
                break;
            case ClamiAssignment assignment:
                Use(assignment.Target, assignment.Operator == "=" ? ClamiUsageKind.Write : ClamiUsageKind.ReadWrite);
                Walk(assignment.Value);
                break;
            case ClamiPrefix { Operator: "&" } prefix:
                Use(prefix.Operand, ClamiUsageKind.Address);
                break;
            case ClamiPrefix { Operator: "++" or "--" } prefix:
                Use(prefix.Operand, ClamiUsageKind.ReadWrite);
                break;
            case ClamiPostfix postfix:
                Use(postfix.Operand, ClamiUsageKind.ReadWrite);
                break;
            case ClamiName or ClamiElement:
                Use((ClamiExpression)node, ClamiUsageKind.Read);
                break;
            case ClamiCall call:
                WalkCall(call);
                break;
            case ClamiLiteral literal:
                WalkLiteral(literal);
                break;
            default:
                WalkChildren(node);
                break;
        }
    }

    private void WalkChildren(ClamiNode node)
    {
        foreach (ClamiNode child in ClamiNodes.ChildrenOf(node))
        {
            Walk(child);
        }
    }

    private void WalkCall(ClamiCall call)
    {
        AddToken(FindProcedure(call.Name), ClamiUsageKind.Call, call.Span);
        if (call.Name == SlbViewSet.GotoFunction && call.Arguments.Count >= 2 &&
            ClamiString.ValueOf(call.Arguments[0]) is string basePath &&
            ClamiString.ValueOf(call.Arguments[1]) is string fileName &&
            viewFiles.TryGetValue(BundleFileSet.ToEntryName(basePath + fileName), out ClamiSymbolDraft? file))
        {
            AddToken(file, ClamiUsageKind.Text, call.Arguments[1].Span);
            foreach (ClamiExpression argument in call.Arguments.Skip(2))
            {
                Walk(argument);
            }

            return;
        }

        WalkChildren(call);
    }

    private void WalkDeclaration(ClamiDeclaration declaration, bool isTopLevel)
    {
        ClamiNameTable names = declaration.Modifier switch
        {
            ClamiModifier.Public => publicNames,
            ClamiModifier.Static => staticNames[0],
            _ => isTopLevel ? viewNames : locals,
        };
        foreach (ClamiVariable variable in declaration.Variables)
        {
            if (variable.Size is not null)
            {
                Walk(variable.Size);
            }

            if (names == locals)
            {
                declared.Add(variable.Name);
            }

            AddToken(names.Variables[variable.Name], ClamiUsageKind.Declaration, variable.NameSpan);
            foreach (ClamiExpression initializer in variable.Initializers)
            {
                Walk(initializer);
            }
        }

        if (declaration.Procedure is ClamiProcedure procedure)
        {
            ClamiNameTable owner = declaration.Modifier != ClamiModifier.None ? names
                : staticNames.Count > 1 ? staticNames[1]
                : viewNames;
            AddToken(owner.Procedures[procedure.Name], ClamiUsageKind.Declaration, procedure.NameSpan);
            BindBody(procedure.Body.Statements, procedure.Parameters);
        }
    }

    private void WalkLiteral(ClamiLiteral literal)
    {
        if (ClamiString.ValueOf(literal) is not { Length: > 0 } text)
        {
            return;
        }

        if (objects.TryGetValue(text, out ClamiSymbolDraft? target))
        {
            AddToken(target, ClamiUsageKind.Text, literal.Span);
        }

        // A string names a view by its path, or by its file name with the path in another string.
        if (viewFiles.TryGetValue(BundleFileSet.ToEntryName(text), out ClamiSymbolDraft? file))
        {
            AddToken(file, ClamiUsageKind.Text, literal.Span);
        }
        else if (!text.Contains('\\'))
        {
            string ending = @"\" + BundleFileSet.ToUpperAscii(text);
            foreach ((_, ClamiSymbolDraft named) in viewFiles.Where(
                f => f.Key.EndsWith(ending, StringComparison.Ordinal)))
            {
                AddToken(named, ClamiUsageKind.Text, literal.Span);
            }
        }
    }

    private void Use(ClamiExpression expression, ClamiUsageKind kind)
    {
        switch (expression)
        {
            case ClamiName name:
                ClamiSymbolDraft symbol = FindVariable(name.Name);
                AddToken(
                    symbol, kind == ClamiUsageKind.Read && (symbol.IsArray || symbol.Kind == ClamiSymbolKind.Procedure)
                        ? ClamiUsageKind.Address : kind, name.Span);
                break;
            case ClamiElement element:
                AddToken(FindVariable(element.Name), kind, element.Span);
                Walk(element.Index);
                break;
            case ClamiParenthesized parenthesized:
                Use(parenthesized.Inner, kind);
                break;
            default:
                Walk(expression);
                break;
        }
    }

    private ClamiSymbolDraft FindVariable(string name)
    {
        if (ClamiBuiltins.Constants.Contains(name))
        {
            return Undeclared(ClamiSymbolKind.Constant, name);
        }

        if (declared.Contains(name))
        {
            return locals.Variables[name];
        }

        foreach (ClamiNameTable names in staticNames.Append(viewNames).Append(publicNames).Append(locals))
        {
            // The name of a procedure without "(" is its address.
            if (names.Variables.TryGetValue(name, out ClamiSymbolDraft? symbol) ||
                names.Procedures.TryGetValue(name, out symbol))
            {
                return symbol;
            }
        }

        return Undeclared(ClamiSymbolKind.Unknown, name);
    }

    private ClamiSymbolDraft FindProcedure(string name)
    {
        if (ClamiBuiltins.Functions.Contains(name))
        {
            return Undeclared(ClamiSymbolKind.Function, name);
        }

        foreach (ClamiNameTable names in staticNames.Append(viewNames).Append(publicNames))
        {
            if (names.Procedures.TryGetValue(name, out ClamiSymbolDraft? symbol))
            {
                return symbol;
            }
        }

        return Undeclared(ClamiSymbolKind.Unknown, name);
    }

    private ClamiSymbolDraft Undeclared(ClamiSymbolKind kind, string name)
    {
        if (!undeclared.TryGetValue((kind, name), out ClamiSymbolDraft? symbol))
        {
            symbol = new ClamiSymbolDraft(kind, ClamiScope.None, name);
            undeclared[(kind, name)] = symbol;
            drafts.Add(symbol);
        }

        return symbol;
    }

    private void AddViewReference(SlbReference reference, string text)
    {
        if (viewFiles.TryGetValue(BundleFileSet.ToEntryName(reference.Path), out ClamiSymbolDraft? symbol))
        {
            Add(symbol, ClamiUsageKind.Reference, reference.Location, text);
        }
    }

    private void AddToken(ClamiSymbolDraft symbol, ClamiUsageKind kind, ClamiSpan span)
    {
        Add(symbol, kind, span.Location, LineOf(span));
        if (kind != ClamiUsageKind.Text)
        {
            symbol.Names.Add((tree, span.Start, view.Name));
        }
    }

    private void Add(ClamiSymbolDraft symbol, ClamiUsageKind kind, SlbLocation location, string text) =>
        symbol.Usages.Add((kind, location, text, view.Name));

    /// <summary>
    /// Gets the text of the tokens on the line of a name. A line of the preprocessed code can hold several lines of
    /// the file.
    /// </summary>
    private string LineOf(ClamiSpan span)
    {
        IReadOnlyList<ClamiSyntaxToken> tokens = tree.Tokens;
        int low = 0;
        int high = tokens.Count - 1;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            (low, high) = tokens[middle].Token.Start <= span.Start ? (middle, high) : (low, middle - 1);
        }

        bool IsOnLine(int i) => i >= 0 && i < tokens.Count &&
            tokens[i].Location.Line == span.Location.Line && tokens[i].Location.Path == span.Location.Path;

        int first = low;
        int last = low;
        while (IsOnLine(first - 1))
        {
            --first;
        }

        while (IsOnLine(last + 1))
        {
            ++last;
        }

        int start = tokens[first].Token.Start;
        ReadOnlySpan<byte> line = tree.Code.Span[start..(tokens[last].Token.Start + tokens[last].Token.Length)];
        int end = line.IndexOfAny((byte)'\r', (byte)'\n');
        return Windows1252.Decode(end < 0 ? line : line[..end]);
    }
}
