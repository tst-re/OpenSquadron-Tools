using System.Text;
using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Clami;
using OpenSquadron.Core.Formats.Clami.Syntax;
using OpenSquadron.Core.Formats.Slb;
using OpenSquadron.Core.Tests.Formats.Slb;

namespace OpenSquadron.Core.Tests.Formats.Clami;

/// <summary>
/// <see cref="ClamiParser"/>: the tree, the roles of the tokens, the errors and the warnings about expressions that
/// the engine evaluates differently from C. The results of the engine in the comments and names were checked by
/// running the examples in its script compiler and interpreter.
/// </summary>
public class ClamiParserTests
{
    private const string Folder = @"\SCOUNDREL\DATA\FETT\TEST\";

    private static SlbCheckResult Check(string code, params (string Name, byte[] Data)[] others)
    {
        BundleFileSet files =
            SlbCheckerTests.Files([(Folder + "MAIN.S", Encoding.Latin1.GetBytes(code)), .. others]);
        return new SlbChecker(files).Check(files.Find(Folder + "MAIN.S")!);
    }

    private static ClamiSyntaxTree Tree(string code)
    {
        SlbCheckResult result = Check(code);
        Assert.Empty(result.Diagnostics);
        return Assert.IsType<ClamiSyntaxTree>(result.Script);
    }

    private static string[] Codes(string code) => [.. Check(code).Diagnostics.Select(d => d.Code)];

    private static string Show(IEnumerable<ClamiNode> nodes) => string.Join(" ", nodes.Select(Show));

    /// <summary>Writes a node with its structure in parentheses.</summary>
    private static string Show(ClamiNode? node) => node switch
    {
        null => "none",
        ClamiEmptyExpression => "empty",
        ClamiLiteral n => n.Text,
        ClamiName n => n.Name,
        ClamiElement n => $"{n.Name}[{Show(n.Index)}]",
        ClamiCall n => $"{n.Name}({string.Join(", ", n.Arguments.Select(Show))})",
        ClamiParenthesized n => $"<{Show(n.Inner)}>",
        ClamiPrefix n => $"({n.Operator} {Show(n.Operand)})",
        ClamiPostfix n => $"({Show(n.Operand)} {n.Operator})",
        ClamiBinary n => $"({Show(n.Left)} {n.Operator} {Show(n.Right)})",
        ClamiAssignment n => $"({Show(n.Target)} {n.Operator} {Show(n.Value)})",
        ClamiConditional n => $"({Show(n.Condition)} ? {Show(n.WhenTrue)} : {Show(n.WhenFalse)})",
        ClamiBlock n => $"{{{Show(n.Statements)}}}",
        ClamiEmptyStatement => ";",
        ClamiSkippedStatement => "skipped",
        ClamiExpressionStatement n => Show(n.Expression) + (n.EndsWithComma ? "," : ";"),
        ClamiIf n => $"if({Show(n.Condition)}, {Show(n.Then)}, {Show(n.Else)})",
        ClamiWhile n => $"while({Show(n.Condition)}, {Show(n.Body)})",
        ClamiDo n => $"do({Show(n.Body)}, {Show(n.Condition)})",
        ClamiFor n => $"for({Show(n.Initializers)} | {Show(n.Conditions)} | {Show(n.Steps)}, {Show(n.Body)})",
        ClamiReturn n => $"return({Show(n.Value)})",
        ClamiDeclaration n => $"{n.Modifier} {n.TypeName}: {Show(n.Variables)}{Show(n.Procedure, "")}",
        ClamiVariable n => n.Name + (n.Size is null ? "" : $"[{Show(n.Size)}]") +
            (n.Initializers.Count == 0 ? "" : $"={{{Show(n.Initializers)}}}"),
        ClamiProcedure n => $"{n.Name}({string.Join(", ", n.Parameters.Select(Show))}) {Show(n.Body)}",
        ClamiParameter n => $"{n.TypeName} {n.Name}",
        _ => throw new ArgumentException(node.GetType().Name),
    };

    private static string Show(ClamiNode? node, string none) => node is null ? none : Show(node);

    [Theory]
    [InlineData(";", ";")]
    [InlineData("f();", "f();")]
    [InlineData("f(1, x), g();", "f(1, x), g();")]
    [InlineData("{ f(); { } }", "{f(); {}}")]
    [InlineData("if (a) f();;", "if(a, f();, none) ;")]
    [InlineData("if (a) f(); else g();", "if(a, f();, g();)")]
    [InlineData("if (a) { if (b) f(); else g(); }", "if(a, {if(b, f();, g();)}, none)")]
    [InlineData("if (a) if (b) f(); else g();", "if(a, if(b, f();, g();), none)")]
    [InlineData("while (a) f();", "while(a, f();)")]
    [InlineData("do f(); while (a);", "do(f();, a)")]
    [InlineData("do { f(); } while (a);", "do({f();}, a)")]
    [InlineData("for (i = 0, j = 1; i < 3; i++) f();", "for((i = 0) (j = 1) | (i < 3) | (i ++), f();)")]
    [InlineData("for (;;) ;", "for( |  | , ;)")]
    [InlineData("return;", "return(empty)")]
    [InlineData("return a + 1;", "return((a + 1))")]
    public void Statements_are_parsed(string code, string expected)
    {
        Assert.Equal(expected, Show(Tree(code).Statements));
    }

    [Theory]
    [InlineData("long x;", "None long: x")]
    [InlineData("static int a = 1, b, c[3];", "Static int: a={1} b c[3]")]
    [InlineData("public long t[2] = {1, 2};", "Public long: t[2]={1 2}")]
    [InlineData("char s[9] = \"ab\";", "None char: s[9]={\"ab\"}")]
    [InlineData("int a[] = {};", "None int: a[empty]")]
    [InlineData("int a = ;", "None int: a={empty}")]
    [InlineData("#define LIMIT 10\r\n", "None #define: LIMIT={10}")]
    [InlineData("int f() { }", "None int: f() {}")]
    [InlineData("static long f(pint p, long n) { return p[n]; }", "Static long: f(pint p, long n) {return(p[n])}")]
    [InlineData("int a = 1, f() { return a; }", "None int: a={1}f() {return(a)}")]
    public void Declarations_are_parsed(string code, string expected)
    {
        Assert.Equal(expected, Show(Tree(code).Statements));
    }

    [Theory]
    [InlineData("a || b && c | d ^ e & f == g < h << i + j * k",
        "(a || (b && (c | (d ^ (e & (f == (g < (h << (i + (j * k))))))))))")]
    [InlineData("a * b + c << d < e == f & g ^ h | i && j || k",
        "((((((((((a * b) + c) << d) < e) == f) & g) ^ h) | i) && j) || k)")]
    [InlineData("a - b - c", "((a - b) - c)")]
    [InlineData("a / b % c", "((a / b) % c)")]
    [InlineData("a = b += c", "(a = (b += c))")]
    [InlineData("a ? b : c ? d : e", "(a ? b : (c ? d : e))")]
    [InlineData("!a == b", "((! a) == b)")]
    [InlineData("-a * b", "((- a) * b)")]
    [InlineData("a[i + 1]++", "(a[(i + 1)] ++)")]
    [InlineData("f(&x, , 'c')", "f((& x), empty, 'c')")]
    [InlineData("(a + b) * c", "(<(a + b)> * c)")]
    [InlineData("a[]", "a[empty]")]
    [InlineData("x + string + if", "((x + string) + if)")]
    public void Expressions_are_grouped_by_the_levels_of_the_operators(string code, string expected)
    {
        Assert.Equal(expected + ";", Show(Tree(code + ";").Statements));
    }

    [Fact]
    public void Every_token_has_the_role_of_its_place()
    {
        ClamiSyntaxTree tree = Tree(
            "/* c */ static long string = 1, a[2]; int f(long p) { if (p) return g(string, \"s\"); } // end");

        (string, ClamiTokenRole)[] expected =
        [
            ("/* c */", ClamiTokenRole.Comment), ("static", ClamiTokenRole.Keyword), ("long", ClamiTokenRole.Type),
            ("string", ClamiTokenRole.VariableDeclaration), ("=", ClamiTokenRole.Operator),
            ("1", ClamiTokenRole.Literal), (",", ClamiTokenRole.Punctuation),
            ("a", ClamiTokenRole.VariableDeclaration), ("[", ClamiTokenRole.Punctuation),
            ("2", ClamiTokenRole.Literal), ("]", ClamiTokenRole.Punctuation), (";", ClamiTokenRole.Punctuation),
            ("int", ClamiTokenRole.Type), ("f", ClamiTokenRole.ProcedureDeclaration),
            ("(", ClamiTokenRole.Punctuation), ("long", ClamiTokenRole.Type),
            ("p", ClamiTokenRole.ParameterDeclaration), (")", ClamiTokenRole.Punctuation),
            ("{", ClamiTokenRole.Punctuation), ("if", ClamiTokenRole.Keyword), ("(", ClamiTokenRole.Punctuation),
            ("p", ClamiTokenRole.NameUse), (")", ClamiTokenRole.Punctuation), ("return", ClamiTokenRole.Keyword),
            ("g", ClamiTokenRole.Call), ("(", ClamiTokenRole.Punctuation), ("string", ClamiTokenRole.NameUse),
            (",", ClamiTokenRole.Punctuation), ("\"s\"", ClamiTokenRole.Literal),
            (")", ClamiTokenRole.Punctuation), (";", ClamiTokenRole.Punctuation), ("}", ClamiTokenRole.Punctuation),
            ("// end", ClamiTokenRole.Comment),
        ];
        Assert.Equal(expected, tree.Tokens.Select(t => (tree.TextOf(t), t.Role)));
    }

    [Fact]
    public void Nodes_give_their_place_in_the_file_they_come_from()
    {
        SlbCheckResult result = Check(
            "#include \"test\\\\part.s\"\r\n  show( x );\r\n",
            (Folder + "PART.S", "\r\nlong x;"u8.ToArray()));

        Assert.Empty(result.Diagnostics);
        ClamiSyntaxTree tree = result.Script!;
        Assert.Collection(
            tree.Statements,
            s =>
            {
                Assert.EndsWith("PART.S", s.Span.Location.Path, StringComparison.Ordinal);
                Assert.Equal((2, 1), (s.Span.Location.Line, s.Span.Location.Column));
            },
            s =>
            {
                Assert.EndsWith("MAIN.S", s.Span.Location.Path, StringComparison.Ordinal);
                Assert.Equal((2, 3), (s.Span.Location.Line, s.Span.Location.Column));
                Assert.Equal("show( x );", Encoding.Latin1.GetString(tree.Code.Span.Slice(s.Span.Start, s.Span.Length)));
                ClamiCall call = Assert.IsType<ClamiCall>(Assert.IsType<ClamiExpressionStatement>(s).Expression);
                Assert.Equal(9, Assert.Single(call.Arguments).Span.Location.Column);
            });
    }

    [Fact]
    public void View_has_the_tree_of_each_script_block()
    {
        SlbCheckResult result = SlbCheckerTests.Check(
            SlbSample.View(SlbSample.Graphic("Button", SlbSample.Code("press(1);")), enter: SlbSample.Code("long x;")));

        Assert.Empty(result.Diagnostics);
        Assert.Equal("press(1);", Show(result.View!.Objects[0].Script.Syntax!.Statements));
        Assert.Equal("None long: x", Show(result.View.ViewScripts[0].Syntax!.Statements));
        Assert.Null(result.View.ViewScripts[1].Syntax);
    }

    [Theory]
    [InlineData("x = 1 2;", "SLB140", 7)]
    [InlineData("x = ;", "SLB140", 5)]
    [InlineData("x = a + ;", "SLB140", 9)]
    [InlineData("f(-(c -= 1));", "SLB140", 7)]
    [InlineData("f(-1 + (b &= 1));", "SLB140", 11)]
    [InlineData("f(-1 & 255);", "SLB143", 6)]
    [InlineData("f((-1) & (a + 1));", "SLB143", 8)]
    [InlineData("long a b;", "SLB140", 8)]
    [InlineData("long a, ;", "SLB140", 9)]
    [InlineData("static x;", "SLB140", 8)]
    [InlineData("int a = {1};", "SLB140", 9)]
    [InlineData("int a[2] = 5;", "SLB140", 12)]
    [InlineData("int a[2][2];", "SLB140", 9)]
    [InlineData("int *p;", "SLB140", 5)]
    [InlineData("x = *p;", "SLB140", 5)]
    [InlineData("x = (int)5;", "SLB140", 10)]
    [InlineData("f(, 1);", "SLB140", 3)]
    [InlineData("int f(void) { }", "SLB140", 7)]
    [InlineData("int f(int a,) { }", "SLB140", 13)]
    [InlineData("int f(int a);", "SLB140", 13)]
    [InlineData("else f();", "SLB140", 1)]
    [InlineData("if a f();", "SLB140", 4)]
    [InlineData("do f(); until (a);", "SLB140", 9)]
    [InlineData("a ? b;", "SLB140", 6)]
    [InlineData("{ f() }", "SLB140", 7)]
    [InlineData("while (a) { break; }", "SLB141", 13)]
    [InlineData("while (a) { continue; }", "SLB141", 13)]
    [InlineData("goto x;", "SLB141", 1)]
    [InlineData("unsigned int a;", "SLB141", 1)]
    [InlineData("static signed int a;", "SLB141", 8)]
    [InlineData("5 = a;", "SLB143", 3)]
    [InlineData("a + b = c;", "SLB143", 7)]
    [InlineData("f()++;", "SLB143", 4)]
    [InlineData("a = &5;", "SLB143", 5)]
    [InlineData("(a) = 1;", null, 0)]
    [InlineData("for (;;i++, j++) ;", "SLB146", 8)]
    public void Code_the_engine_ends_the_script_at_is_an_error(string code, string? expected, int column)
    {
        List<SlbDiagnostic> diagnostics = [.. Check(code).Diagnostics];

        if (expected is null)
        {
            Assert.Empty(diagnostics);
            return;
        }

        SlbDiagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Equal((expected, SlbSeverity.Error, column),
            (diagnostic.Code, diagnostic.Severity, diagnostic.Location.Column));
    }

    [Fact]
    public void Name_that_starts_with_a_digit_is_an_error()
    {
        // The engine creates the variable, but reads a number wherever the name is used.
        Assert.Equal([SlbCodes.SyntaxError], Codes("long 5;"));
    }

    [Fact]
    public void Proc_word_is_a_statement_of_its_own()
    {
        Assert.Equal("if(a, ;, none) f();", Show(Tree("if (a) #proc f();").Statements));
    }

    [Theory]
    [InlineData("#include \"missing.s\"\r\nx = 1 2;\r\n")]
    [InlineData("#include <missing>\r\nx = 1 2;\r\n")]
    public void Statement_after_an_unresolved_include_is_checked(string code)
    {
        SlbCheckResult result = Check(code);

        Assert.Equal([SlbCodes.IncludeNotFound, SlbCodes.SyntaxError], result.Diagnostics.Select(d => d.Code));
        Assert.Equal("skipped skipped", Show(result.Script!.Statements));
    }

    [Theory]
    [InlineData("while (a) if (b) x y; else g();")]
    [InlineData("for (;;) if (a) x y; else g();")]
    [InlineData("if (a) if (b) x y; else g(); else h();")]
    [InlineData("if (a) f(); else if (b) x y; else g();")]
    public void Else_of_a_skipped_if_is_no_further_error(string code)
    {
        Assert.Equal([SlbCodes.SyntaxError], Codes(code));
    }

    [Theory]
    [InlineData("(2 + 3 * 4)")]
    [InlineData("10 + (2 + 3 * 4)")]
    [InlineData("(a == b && c == d)")]
    [InlineData("(5 - -2)")]
    [InlineData("n = (a ? 2 : 3)")]
    [InlineData("10 + (a ? 2 : 3)")]
    [InlineData("n = (a < b && b < c)")]
    [InlineData("!!a")]
    [InlineData("!-a")]
    [InlineData("-~a")]
    [InlineData("-2 - 3")]
    [InlineData("-5 + 2 - 1")]
    [InlineData("-a & b")]
    [InlineData("&a - b")]
    [InlineData("a ? (b ? 2 : 3) : 4")]
    [InlineData("a ? 2 : (b ? 3 : 4)")]
    public void Expression_with_another_result_than_in_C_is_a_warning(string code)
    {
        SlbDiagnostic diagnostic = Assert.Single(Check($"f({code});").Diagnostics);

        Assert.Equal((SlbCodes.DiffersFromC, SlbSeverity.Warning), (diagnostic.Code, diagnostic.Severity));
    }

    [Theory]
    [InlineData("(2 * 3 + 4)")]
    [InlineData("(10 - 3 - 2)")]
    [InlineData("((a == b) && (c == d))")]
    [InlineData("2 + 3 * 4")]
    [InlineData("a == b && c == d || !e")]
    [InlineData("2 * (3 + 4) * 5")]
    [InlineData("(a ? 2 : 3)")]
    [InlineData("(a ? 2 : 3) + 5")]
    [InlineData("a ? 2 : b ? 3 : 4")]
    [InlineData("a == 1 ? 7 : 8")]
    [InlineData("n = a ? 2 : 3")]
    [InlineData("-(-3)")]
    [InlineData("!(!a)")]
    [InlineData("0 - a - b")]
    [InlineData("5 - -2")]
    [InlineData("-a + b * -c")]
    [InlineData("!a - b - c")]
    [InlineData("-a[b - c]")]
    [InlineData("-g(b - c)")]
    [InlineData("b + ++a")]
    [InlineData("++a + 1")]
    [InlineData("++a + ++b")]
    [InlineData("--a + --b")]
    [InlineData("a++ + b")]
    [InlineData("++a[b]")]
    [InlineData("++a + (b = 5)")]
    [InlineData("a && g()")]
    public void Expression_with_the_result_of_C_has_no_warning(string code)
    {
        Assert.Empty(Codes($"f({code});"));
    }

    [Theory]
    [InlineData("++a + b")]
    [InlineData("++i < n")]
    [InlineData("--a * b[1]")]
    [InlineData("(++a) + b")]
    [InlineData("--a + ++b")]
    public void Increment_that_reaches_a_later_variable_is_a_warning(string code)
    {
        Assert.Equal([SlbCodes.IncrementSpreads], Codes($"f({code});"));
    }

    [Theory]
    [InlineData("a && (b = 1)")]
    [InlineData("a || b++")]
    [InlineData("a ? b++ : c")]
    [InlineData("a || b && (c = 1)")]
    public void Change_that_C_would_not_always_make_is_a_warning(string code)
    {
        Assert.Equal([SlbCodes.AlwaysEvaluated], Codes($"f({code});"));
    }

    [Theory]
    [InlineData("a ? b ? 1 : 2 : 3")]
    [InlineData("a ? (2 + 3 * 4) : 5")]
    [InlineData("a ? b = 1 : 2")]
    public void Conditional_the_engine_cannot_resolve_is_an_error(string code)
    {
        Assert.Contains(SlbCodes.MalformedConditional, Codes($"f({code});"));
    }

    [Fact]
    public void Limits_of_the_engine_are_errors()
    {
        string sixteen = string.Join(", ", Enumerable.Repeat("1", 16));
        string fourteen = string.Concat(Enumerable.Repeat("1 + (", 13)) + "1" + new string(')', 13);

        Assert.Empty(Codes($"f({sixteen});"));
        Assert.Equal([SlbCodes.LimitExceeded], Codes($"f({sixteen}, 1);"));
        Assert.Empty(Codes($"f({fourteen});"));
        Assert.Equal([SlbCodes.LimitExceeded], Codes($"f(1 + ({fourteen}));"));
    }

    [Theory]
    [InlineData("if (a) f(), g();", new[] { "SLB153" })]
    [InlineData("if (a) f(); else g(), h();", new[] { "SLB153" })]
    [InlineData("while (a) f(), g();", new[] { "SLB153" })]
    [InlineData("if (a) f(), g(); else h();", new[] { "SLB153", "SLB140" })]
    [InlineData("return a, b;", new[] { "SLB153" })]
    [InlineData("if (a) { f(), g(); }", new string[0])]
    [InlineData("f(), g();", new string[0])]
    public void Comma_that_ends_a_dependent_statement_is_a_warning(string code, string[] expected)
    {
        Assert.Equal(expected, Codes(code));
    }

    [Theory]
    [InlineData("f()", "SLB154")]
    [InlineData("a = 1 // end", "SLB154")]
    [InlineData("int a = 1", "SLB154")]
    [InlineData("do f(); while (a)", "SLB154")]
    [InlineData("if (a) if (b) f();", "SLB155")]
    [InlineData("if (a) f(); else if (b) g();", "SLB155")]
    [InlineData("while (a) if (b) f();", "SLB155")]
    [InlineData("for (;;) if (b) { f(); }", "SLB155")]
    [InlineData("if (a) f();", null)]
    [InlineData("if (a) { if (b) f(); }", null)]
    [InlineData("if (a) if (b) f(); else g();", null)]
    [InlineData("while (a) if (b) f();;", null)]
    public void End_of_the_code_that_the_engine_logs_an_error_at_is_a_warning(string code, string? expected)
    {
        Assert.Equal(expected is null ? [] : [expected], Codes(code));
    }

    [Theory]
    [InlineData("int f() { g(\"}\"); }", true)]
    [InlineData("int f() { g('{'); }", true)]
    [InlineData("int f() { g(\"a//b\"); }", true)]
    [InlineData("int f() { g(\"/*\"); }", true)]
    [InlineData("int f() { g(\"{a}\"); }", false)]
    [InlineData("int f() { g(\"a//b\");\r\n }", false)]
    [InlineData("int f() { /* } */ g(1); // }\r\n }", false)]
    [InlineData("g(\"}\");", false)]
    public void Literal_that_moves_the_end_of_a_procedure_is_an_error(string code, bool moved)
    {
        Assert.Equal(moved ? [SlbCodes.ProcedureEndMoved] : [], Codes(code));
    }

    [Fact]
    public void Parser_goes_on_after_a_statement_with_an_error()
    {
        SlbCheckResult result = Check(
            "a = 1;\r\n" +
            "b = 1 2;\r\n" +
            "int f() {\r\n  long 5;\r\n  g();\r\n}\r\n" +
            "if (x y) { h(); } else k();\r\n" +
            "f(;);\r\nint d = ;\r\ne = 3 4;\r\n");

        Assert.Equal([2, 4, 7, 8, 10], result.Diagnostics.Select(d => d.Location.Line));
        Assert.All(result.Diagnostics, d => Assert.Equal(SlbCodes.SyntaxError, d.Code));
        Assert.Equal(
            "(a = 1); skipped None int: f() {skipped g();} skipped k(); skipped None int: d={empty} skipped",
            Show(result.Script!.Statements));
        Assert.Contains(result.Script.Tokens, t => t.Role == ClamiTokenRole.Unparsed);
    }

    [Theory]
    [InlineData("a = 1 @ 2;", "SLB106")]
    [InlineData("a = (1;", "SLB109")]
    [InlineData("a = \"b;", "SLB102")]
    public void Error_of_a_token_or_bracket_is_reported_once(string code, string expected)
    {
        Assert.Equal([expected], Codes(code));
    }

    [Fact]
    public void Deep_nesting_is_an_error_and_a_long_expression_is_not()
    {
        string open = new('(', 5000);
        string close = new(')', 5000);
        string blocks = string.Concat(Enumerable.Repeat("if (a) {", 5000)) + new string('}', 5000);

        Assert.Equal([SlbCodes.LimitExceeded], Codes($"f({open}1{close});"));
        Assert.Equal([SlbCodes.LimitExceeded], Codes(blocks).Distinct());
        Assert.Equal([SlbCodes.LimitExceeded], Codes($"f({new string('~', 5000)}1);"));
        Assert.Equal(
            [SlbCodes.LimitExceeded], Codes($"a{string.Concat(Enumerable.Repeat(" ++", 50000))};"));
        Assert.Empty(Codes($"f(1{string.Concat(Enumerable.Repeat(" + 1", 20000))});"));
    }
}
