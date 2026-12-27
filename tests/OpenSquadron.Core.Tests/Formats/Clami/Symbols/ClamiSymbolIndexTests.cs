using OpenSquadron.Core.Formats.Clami.Symbols;
using OpenSquadron.Core.Formats.Slb;
using OpenSquadron.Core.Tests.Formats.Slb;

namespace OpenSquadron.Core.Tests.Formats.Clami.Symbols;

/// <summary>
/// <see cref="ClamiSymbolIndex"/>: the scopes of the game, the kinds of usages, and names shared by several views.
/// </summary>
public class ClamiSymbolIndexTests
{
    private const string Folder = SlbSample.Folder;

    private static ClamiSymbolIndex Index(params (string Name, byte[] Data)[] files) => ClamiSymbolIndex.Build(
        SlbViewSet.Load(
            SlbCheckerTests.Files(files), files.Where(f => f.Name.EndsWith(".SLB", StringComparison.Ordinal))
                .Select(f => f.Name)));

    private static (string Name, byte[] Data) View(string name, params string[] lines) =>
        (Folder + name + ".SLB", SlbSample.Bytes(SlbSample.View([], enter: SlbSample.FCode(lines))));

    private static ClamiSymbolIndex Index(params string[] lines) => Index(View("A", lines));

    /// <summary>
    /// Writes the symbols of a name: scope and kind, then each usage as the line in the script, from 1, and its kind.
    /// </summary>
    private static string[] Show(ClamiSymbolIndex index, string name) =>
    [
        .. index.Find(name).Select(s => $"{s.Scope} {s.Kind}: " + string.Join(
            ", ", s.Usages.Select(u => $"{u.Location.Line - 5} {u.Kind}")))
    ];

    [Fact]
    public void Every_kind_of_usage_is_told_apart()
    {
        ClamiSymbolIndex index = Index(
            "long a, b[4];",
            "a = 1;",
            "a += 2;",
            "a++;",
            "--a;",
            "f(a, &a, b);",
            "b[a] = b[0];",
            "long f(long x, long y, long z) { return x; }");

        Assert.Equal(
            ["View Variable: 1 Declaration, 2 Write, 3 ReadWrite, 4 ReadWrite, 5 ReadWrite, 6 Read, 6 Address, 7 Read"],
            Show(index, "a"));
        Assert.Equal(["View Variable: 1 Declaration, 6 Address, 7 Write, 7 Read"], Show(index, "b"));
        Assert.Equal(["View Procedure: 6 Call, 8 Declaration"], Show(index, "f"));
        Assert.Equal(["Local Parameter: 8 Declaration, 8 Read"], Show(index, "x"));
    }

    [Fact]
    public void Usages_have_the_place_and_line_of_the_name()
    {
        ClamiUsage usage = Index("long a;", "   if (a)  a = 2;").Find("a").Single().Usages[1];

        Assert.Equal((7, 8), (usage.Location.Line, usage.Location.Column));
        Assert.Equal("if (a)  a = 2;", usage.Text);
        Assert.Equal(["A.SLB"], usage.Views);
    }

    [Fact]
    public void The_line_of_a_directive_does_not_run_into_the_next_line()
    {
        ClamiSymbolIndex index = Index("#define ONE 1", "#define TWO 2", "long a = TWO; // text", "long b;");

        Assert.Equal(["#define TWO=2", "long a = TWO; // text"], index.Find("TWO").Single().Usages.Select(u => u.Text));
    }

    [Fact]
    public void A_name_in_a_comment_or_as_a_part_of_a_word_is_no_usage()
    {
        ClamiSymbolIndex index = Index("long a;", "// a", "/* a */", "long aa;", "gra_RefreshRect(aa, 0, 0, 0);");

        Assert.Equal(["View Variable: 1 Declaration"], Show(index, "a"));
    }

    [Fact]
    public void A_local_variable_hides_the_one_of_the_view_from_its_declaration_on()
    {
        ClamiSymbolIndex index = Index(
            "long a;",
            "long f() {",
            "a = 1;",
            "long a = 2;",
            "return a;",
            "}",
            "a = 3;");

        Assert.Equal(
            ["View Variable: 1 Declaration, 3 Write, 7 Write", "Local Variable: 4 Declaration, 5 Read"],
            Show(index, "a"));
    }

    [Fact]
    public void Blocks_are_no_scopes()
    {
        ClamiSymbolIndex index = Index("{ long a; }", "a = 1;");

        Assert.Equal(["Local Variable: 1 Declaration, 2 Write"], Show(index, "a"));
    }

    [Fact]
    public void A_local_variable_used_before_its_declaration_is_found_when_no_other_has_the_name()
    {
        Assert.Equal(["Local Variable: 1 Write, 1 Declaration"], Show(Index("while (0) { a = 1; long a; }"), "a"));
    }

    [Fact]
    public void A_procedure_does_not_see_the_local_variables_of_its_caller()
    {
        ClamiSymbolIndex index = Index("{ long a; f(); }", "long f() { return a; }");

        Assert.Equal(["Local Variable: 1 Declaration", "None Unknown: 2 Read"], Show(index, "a"));
    }

    [Fact]
    public void A_variable_declared_with_the_name_of_a_parameter_is_the_parameter()
    {
        Assert.Equal(
            ["Local Parameter: 1 Declaration, 1 Declaration, 1 Read"],
            Show(Index("long f(long a) { long a; return a; }"), "a"));
    }

    [Fact]
    public void Static_names_belong_to_the_procedure_or_the_script()
    {
        ClamiSymbolIndex index = Index(
            "static long a;",
            "long f() { static long a; return a; }",
            "long g() { return a; }",
            "static long h() { return 1; }",
            "h();");

        Assert.Equal(
            ["Static Variable: 1 Declaration, 3 Read", "Static Variable: 2 Declaration, 2 Read"], Show(index, "a"));
        Assert.Equal(["Static Procedure: 4 Declaration, 5 Call"], Show(index, "h"));
    }

    [Fact]
    public void Public_names_are_known_in_all_views()
    {
        ClamiSymbolIndex index = Index(
            View("A", "public long a;", "public long f() { return 1; }"), View("B", "a = f();"));

        ClamiSymbol a = Assert.Single(index.Find("a"));
        Assert.Equal(ClamiScope.Public, a.Scope);
        Assert.Equal(["A.SLB", "B.SLB"], a.Usages.SelectMany(u => u.Views));
        Assert.Equal(2, Assert.Single(index.Find("f")).Usages.Count);
    }

    [Fact]
    public void Names_of_the_view_are_not_known_in_other_views()
    {
        ClamiSymbolIndex index = Index(View("A", "long a;"), View("B", "a = 1;"));

        Assert.Equal(["View Variable: 1 Declaration", "None Unknown: 1 Write"], Show(index, "a"));
    }

    [Fact]
    public void The_scripts_of_objects_and_layers_share_the_names_of_the_view()
    {
        ClamiSymbolIndex index = ClamiSymbolIndex.Build(SlbViewSet.Load(
            SlbCheckerTests.Files(
                (Folder + "A.SLB", SlbSample.Bytes(SlbSample.View(
                    SlbSample.Graphic("Box", SlbSample.Code("{ a = 1; }")),
                    enter: SlbSample.FCode("long a;"),
                    overlay: Folder + " layer.slb"))),
                (Folder + "LAYER.SLB", SlbSample.Bytes(SlbSample.View([], loop: SlbSample.Code("a++;"))))),
            [Folder + "a.slb"]));

        ClamiSymbol symbol = Assert.Single(index.Find("a"));
        Assert.Equal(
            [ClamiUsageKind.Write, ClamiUsageKind.Declaration, ClamiUsageKind.ReadWrite],
            symbol.Usages.Select(u => u.Kind));
        Assert.Equal(
            ClamiUsageKind.Reference, Assert.Single(Assert.Single(index.Find("Layer.slb")).Usages).Kind);
    }

    [Fact]
    public void An_included_file_is_one_place_for_all_views_with_its_meaning_in_each()
    {
        ClamiSymbolIndex index = Index(
            (Folder + "LIB.S", "long shared() { return callback(); }"u8.ToArray()),
            View("A", "#include \"test\\\\lib.s\"", "long callback() { return shared(); }"),
            View("B", "#include \"test\\\\lib.s\"", "long callback() { return 2; }"),
            View("C", "#include \"test\\\\lib.s\""));

        ClamiSymbol shared = Assert.Single(index.Find("shared"));
        ClamiUsage declaration = Assert.Single(shared.Usages, u => u.Kind == ClamiUsageKind.Declaration);
        Assert.Equal(["A.SLB", "B.SLB", "C.SLB"], declaration.Views);
        ClamiSymbol[] callbacks = [.. index.Find("callback")];
        Assert.Equal(
            [ClamiSymbolKind.Procedure, ClamiSymbolKind.Procedure, ClamiSymbolKind.Unknown],
            callbacks.Select(s => s.Kind).Order());
        Assert.Equal(
            ["A.SLB", "B.SLB", "C.SLB"],
            callbacks.SelectMany(s => s.Usages).Where(u => u.Kind == ClamiUsageKind.Call)
                .Select(u => Assert.Single(u.Views)).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Builtin_names_come_before_those_of_the_scripts()
    {
        ClamiSymbolIndex index = Index("long NULL;", "NULL = 1;", "long Sleep;", "Sleep = 2;", "Sleep();");

        Assert.Equal(
            ["None Constant: 2 Write", "View Variable: 1 Declaration"], Show(index, "NULL"));
        Assert.Equal(
            ["None Function: 5 Call", "View Variable: 3 Declaration, 4 Write"], Show(index, "Sleep"));
    }

    [Fact]
    public void Objects_and_views_are_found_in_strings_and_fields()
    {
        string[] box = SlbSample.Graphic("Box", SlbSample.Code("obj_ObjectFind(\"Box\"); f(\"box\", \"Boxes\");"));
        box[8] = "\t\t\tBox";
        box[9] = "\t\t\ttest\\\\";
        box[10] = "\t\t\tb.slb";
        ClamiSymbolIndex index = Index(
            (Folder + "A.SLB", SlbSample.Bytes(SlbSample.View(box, enter: SlbSample.Code(
                "ViewGoto(\"test\\\\\", \"B.slb\", 0);")))),
            View("B", "long x;"));

        ClamiSymbol item = Assert.Single(index.Find("Box"));
        Assert.Equal(ClamiSymbolKind.ViewObject, item.Kind);
        Assert.Equal(
            [ClamiUsageKind.Declaration, ClamiUsageKind.Reference, ClamiUsageKind.Text],
            item.Usages.Select(u => u.Kind));
        ClamiSymbol view = Assert.Single(index.Find("b.SLB"));
        Assert.Equal(ClamiSymbolKind.View, view.Kind);
        Assert.Equal([ClamiUsageKind.Reference, ClamiUsageKind.Text], view.Usages.Select(u => u.Kind));
    }

    [Fact]
    public void Two_objects_with_one_name_are_one_symbol_of_the_view()
    {
        ClamiSymbolIndex index = Index((Folder + "A.SLB", SlbSample.Bytes(SlbSample.View(
            [.. SlbSample.Graphic("Box", SlbSample.Code()), .. SlbSample.Graphic("Box", SlbSample.Code())]))));

        Assert.Equal(2, Assert.Single(index.Find("Box")).Usages.Count);
    }

    [Fact]
    public void A_damaged_script_gives_the_usages_that_could_be_read()
    {
        Assert.Equal(
            ["View Variable: 1 Declaration, 3 Write"], Show(Index("long a;", "a = = 1;", "a = 2;"), "a"));
    }

    [Fact]
    public void A_very_long_expression_does_not_exhaust_the_stack()
    {
        string[] lines = ["long a;", "a = a", .. Enumerable.Repeat("+ a", 100_000), ";"];

        Assert.Equal(100_003, Assert.Single(Index(lines).Find("a")).Usages.Count);
    }

    [Fact]
    public void An_included_declaration_is_another_symbol_in_a_block()
    {
        ClamiSymbolIndex index = Index(
            (Folder + "LIB.S", "long a;"u8.ToArray()),
            View("A", "#include \"test\\\\lib.s\"", "a = 1;"),
            View("B", "{", "#include \"test\\\\lib.s\"", "a = 1;", "}"));

        Assert.Equal(
            [(ClamiScope.Local, "B.SLB"), (ClamiScope.View, "A.SLB")],
            index.Find("a").Select(s => (s.Scope, string.Join(",", s.Usages.SelectMany(u => u.Views).Distinct())))
                .Order());
    }

    [Fact]
    public void Views_with_one_file_name_are_told_apart_by_their_paths()
    {
        ClamiSymbolIndex index = Index(
            View("A", "long a;", "f(\"a.slb\");"),
            (Folder + "SUB\\A.SLB", SlbSample.Bytes(SlbSample.View([], overlay: Folder + " a.slb"))));

        Assert.Equal(
            [Folder + "A.SLB", Folder + "SUB\\A.SLB"], Assert.Single(index.Find("a")).Usages[0].Views);
        ClamiSymbol[] views = [.. index.Find("a.slb")];
        Assert.Equal([Folder + "A.SLB", Folder + "SUB\\A.SLB"], views.Select(v => v.Name));
        Assert.Equal(
            [ClamiUsageKind.Text, ClamiUsageKind.Reference], views[0].Usages.Select(u => u.Kind));
        Assert.Equal([ClamiUsageKind.Text], views[1].Usages.Select(u => u.Kind));
    }

    [Fact]
    public void Parentheses_keep_the_kind_of_the_usage()
    {
        Assert.Equal(
            ["View Variable: 1 Declaration, 2 Write, 3 ReadWrite, 4 Address"],
            Show(Index("long a;", "(a) = 1;", "(a)++;", "&(a);"), "a"));
    }

    [Fact]
    public void The_name_of_a_procedure_without_a_call_is_its_address()
    {
        Assert.Equal(
            ["View Procedure: 1 Declaration, 2 Address"],
            Show(Index("long f() { return 1; }", "long a = f;"), "f"));
    }

    [Fact]
    public void A_name_of_the_view_comes_before_a_public_one()
    {
        ClamiSymbolIndex index = Index(View("A", "public long a;"), View("B", "long a;", "a = 1;"));

        Assert.Equal(["Public Variable: 1 Declaration", "View Variable: 1 Declaration, 2 Write"], Show(index, "a"));
    }

    [Fact]
    public void Procedures_inside_a_procedure_are_found()
    {
        ClamiSymbolIndex index = Index(
            "long g() {",
            "long a;",
            "static long f() { return 1; }",
            "long h() { return a; }",
            "return f() + h();",
            "}",
            "f();");

        Assert.Equal(["Static Procedure: 3 Declaration, 5 Call", "None Unknown: 7 Call"], Show(index, "f"));
        Assert.Equal(["Static Procedure: 4 Declaration, 5 Call"], Show(index, "h"));
        Assert.Equal(["Local Variable: 2 Declaration", "None Unknown: 4 Read"], Show(index, "a"));
    }

    [Fact]
    public void A_procedure_inside_a_procedure_belongs_one_level_further_out()
    {
        ClamiSymbolIndex index = Index(
            "long g() {",
            "long h() {",
            "long f() { return 1; }",
            "return f();",
            "}",
            "return h() + f();",
            "}",
            "long f() { return 2; }",
            "h();",
            "f();");

        Assert.Equal(["Static Procedure: 2 Declaration, 6 Call, 9 Call"], Show(index, "h"));
        Assert.Equal(
            ["Static Procedure: 3 Declaration, 4 Call, 6 Call", "View Procedure: 8 Declaration, 10 Call"],
            Show(index, "f"));
    }

    [Fact]
    public void A_call_that_opens_a_view_names_only_the_view_at_its_path()
    {
        ClamiSymbolIndex index = Index(
            View("A", "ViewGoto(\"test\\\\sub\\\\\", \"b.slb\", 0);"),
            View("B", "long x;"),
            (Folder + "SUB\\B.SLB", SlbSample.Bytes(SlbSample.View([]))));

        ClamiSymbol view = Assert.Single(index.Find("b.slb"));
        Assert.Equal(Folder + "SUB\\B.SLB", view.Name);
        Assert.Equal(ClamiUsageKind.Text, Assert.Single(view.Usages).Kind);
    }
}
