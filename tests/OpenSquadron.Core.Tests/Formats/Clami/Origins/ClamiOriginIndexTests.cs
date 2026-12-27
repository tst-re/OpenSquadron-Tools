using OpenSquadron.Core.Formats.Clami.Origins;
using OpenSquadron.Core.Formats.Clami.Symbols;
using OpenSquadron.Core.Formats.Slb;
using OpenSquadron.Core.Tests.Formats.Slb;

namespace OpenSquadron.Core.Tests.Formats.Clami.Origins;

/// <summary>
/// <see cref="ClamiOriginIndex"/>: the ways a value takes through the scripts, and the sources it ends at.
/// </summary>
public class ClamiOriginIndexTests
{
    private const string Folder = SlbSample.Folder;

    private static (string Name, byte[] Data) View(string name, params string[] lines) =>
        (Folder + name + ".SLB", SlbSample.Bytes(SlbSample.View([], enter: SlbSample.FCode(lines))));

    /// <summary>
    /// Writes the values at the usages of a name of one kind: the argument, then the kind and text of each source.
    /// </summary>
    private static string[] Show(string name, ClamiUsageKind kind, params (string Name, byte[] Data)[] files)
    {
        SlbViewSet views = SlbViewSet.Load(
            SlbCheckerTests.Files(files),
            files.Where(f => f.Name.EndsWith(".SLB", StringComparison.Ordinal)).Select(f => f.Name));
        ClamiSymbolIndex symbols = ClamiSymbolIndex.Build(views);
        ClamiOriginIndex origins = ClamiOriginIndex.Build(views, symbols);
        return
        [
            .. symbols.Find(name).SelectMany(s => s.Usages.Where(u => u.Kind == kind).SelectMany(u => origins.Of(s, u)))
                .Select(v => $"{v.Argument}{v.Parameter}: " + string.Join(
                    ", ", v.Origins.Select(o => $"{o.Kind} {o.Text}").Distinct()))
        ];
    }

    /// <summary>
    /// Writes the sources of the first argument of the call of <c>show</c>, a procedure added to the script.
    /// </summary>
    private static string Shown(params string[] lines) => Assert.Single(
        Show("show", ClamiUsageKind.Call, View("A", [.. lines, "long show(long v) { return 0; }"])))["1v: ".Length..];

    [Theory]
    [InlineData("show(12);", "Number 12")]
    [InlineData("show(-12);", "Number -12")]
    [InlineData("show('a');", "Number 'a'")]
    [InlineData("show(\"text\");", "Text \"text\"")]
    [InlineData("show(NULL);", "Constant NULL")]
    [InlineData("show((3 + 4) * 5);", "Number 3, Number 4, Number 5")]
    [InlineData("show(ctl_MouseGetX());", "Mouse ctl_MouseGetX()")]
    [InlineData("show(GetTime());", "Game GetTime()")]
    [InlineData("long a; show(&a);", "Address &a")]
    [InlineData("show(show);", "Address show")]
    [InlineData("show(nothing);", "Unknown nothing")]
    [InlineData("show(nothing(1));", "Unknown nothing(1)")]
    [InlineData("long a; show(a);", "NotSet a")]
    [InlineData("long a = 1; if (a) a = 2; show(a);", "Number 1, Number 2")]
    [InlineData("long a = 1; a += 5; show(a);", "Number 1, Number 5")]
    [InlineData("long a = 1; a++; show(a);", "Number 1, Number a++")]
    [InlineData("long a, b = 1; a = b; b = a; show(a);", "Number 1")]
    [InlineData("long a, b; a = b = 7; show(a);", "Number 7")]
    [InlineData("show(GetTime() ? 1 : 2);", "Number 1, Number 2")]
    public void Expressions_and_assignments_are_followed(string code, string expected) =>
        Assert.Equal(expected, Shown(code));

    [Theory]
    [InlineData("OBJECT_GETVAL_bounds", "ObjectBounds")]
    [InlineData("GRAPHIC_GETVAL_source_cr", "ObjectBounds")]
    [InlineData("OBJECT_GETVAL_enable", "Game")]
    public void The_property_tells_what_an_object_gives(string property, string kind)
    {
        string call = $"obj_ObjectGetVal(1, {property}, &a, 0, 0, 0)";

        Assert.Equal($"{kind} {call}", Shown("long a;", call + ";", "show(a);"));
    }

    [Fact]
    public void Parameters_are_followed_through_all_callers()
    {
        Assert.Equal(
            "Number 1, Number 2",
            Shown("long f(long skip, long p) { show(p); }", "f(8, 1);", "long g(long q) { f(9, q); }", "g(2);"));
    }

    [Fact]
    public void Results_of_procedures_are_followed()
    {
        Assert.Equal(
            "Number 1, Number 2", Shown("long f() { if (GetTime()) return 1; else return 2; }", "show(f());"));
        Assert.Equal("Number 3", Shown("long f() { long a; a = 3; }", "show(f());"));
        Assert.Equal(
            "Number 1, Unknown f without return",
            Shown("long f() { if (GetTime()) return 1; }", "show(f());"));
    }

    [Fact]
    public void Recursive_procedures_end()
    {
        Assert.Equal("Number 0", Shown("long f(long n) { if (n) return f(n - 1); return 0; }", "show(f(1));"));
    }

    [Fact]
    public void Values_written_through_an_address_are_followed()
    {
        Assert.Equal("Number 5", Shown("long f(plong p) { p[0] = 5; }", "long a;", "f(&a);", "show(a);"));
        Assert.Equal(
            "Number 5",
            Shown("long g(plong q) { q[0] = 5; }", "long f(plong p) { g(p); }", "long a;", "f(&a);", "show(a);"));
        Assert.Equal("Number 6", Shown("long a;", "plong p = &a;", "p[0] = 6;", "show(a);"));
    }

    [Fact]
    public void A_procedure_that_only_reads_an_address_sets_nothing()
    {
        Assert.Equal("NotSet a", Shown("long f(plong p) { return p[0]; }", "long a;", "f(&a);", "show(a);"));
    }

    [Fact]
    public void Values_read_through_a_pointer_are_those_of_the_memory()
    {
        Assert.Equal("Number 4", Shown("long a = 4;", "plong p = &a;", "show(p[0]);"));
        Assert.Equal("Number 1, Number 2", Shown("long f(plong p) { show(p[0]); }", "long a[2] = { 1, 2 };", "f(a);"));
    }

    [Fact]
    public void Elements_of_an_array_are_followed_together()
    {
        Assert.Equal("Number 1, Number 2, Number 3", Shown("long a[2] = { 1, 2 };", "a[0] = 3;", "show(a[1]);"));
    }

    [Fact]
    public void Texts_are_followed_through_copies_and_reported_when_composed()
    {
        Assert.Equal("Text \"one\"", Shown("char a[9];", "strcpy(a, \"one\");", "show(a);"));
        Assert.Equal(
            "Text \"two\"", Shown("char b[9] = \"two\";", "char a[9];", "strcpy(a, b);", "show(a);"));
        Assert.Equal(
            "Text \"y\"",
            Shown("long names[2] = { \"y\", \"y\" };", "char a[9];", "strcpy(a, names[1]);", "show(a);"));
        Assert.Equal(
            "ComposedText sprintf(a, \"%s\", b)",
            Shown("char b[9];", "char a[9];", "sprintf(a, \"%s\", b);", "show(a);"));
        Assert.Equal("NotSet b", Shown("char b[9];", "char a[9];", "sprintf(a, \"%s\", b);", "show(b);"));
    }

    [Fact]
    public void A_builtin_constant_gives_the_arguments_of_its_call()
    {
        Assert.Equal(
            ["1: Number 7", "2: Constant OBJECT_SETVAL_bounds", "3: Number 1"],
            Show("OBJECT_SETVAL_bounds", ClamiUsageKind.Read, View(
                "A", "obj_ObjectSetVal(7, OBJECT_SETVAL_bounds, 1);")));
    }

    [Fact]
    public void Reads_writes_and_declarations_give_their_value()
    {
        (string, byte[]) view = View("A", "long a = 1;", "a = 2;", "a += 3;", "GetTime(a);", "long f(long p) { }",
            "f(9);");

        Assert.Equal(["0: Number 1"], Show("a", ClamiUsageKind.Declaration, view));
        Assert.Equal(["0: Number 2"], Show("a", ClamiUsageKind.Write, view));
        Assert.Equal(["0: Number 1, Number 2, Number 3"], Show("a", ClamiUsageKind.ReadWrite, view));
        Assert.Equal(["0: Number 1, Number 2, Number 3"], Show("a", ClamiUsageKind.Read, view));
        Assert.Equal(["0: Number 9"], Show("p", ClamiUsageKind.Declaration, view));
        Assert.Empty(Show("f", ClamiUsageKind.Declaration, view));
    }

    [Fact]
    public void Views_do_not_mix_except_for_public_names()
    {
        (string, byte[]) lib = (Folder + "LIB.S", "long shared; long out() { GetTime(shared); }"u8.ToArray());
        string include = "#include \"test\\\\lib.s\"";

        Assert.Equal(
            ["0: Number 1"],
            Show("only", ClamiUsageKind.Read, View("A", "long only = 1;", "GetTime(only);"),
                View("B", "long only = 2;")));
        Assert.Equal(
            ["0: Number 1, Number 2"],
            Show("shared", ClamiUsageKind.Read, lib, View("A", include, "shared = 1;"),
                View("B", include, "shared = 2;")));
        Assert.Equal(
            ["0: Number 1, Number 2"],
            Show("all", ClamiUsageKind.Read, View("A", "public long all = 1;", "GetTime(all);"),
                View("B", "all = 2;")));
        Assert.Equal(
            ["0: Number 1, Number 3"],
            Show("p", ClamiUsageKind.Read,
                View("A", "public long f(long p) { GetTime(p); }", "f(1);"), View("B", "f(3);")));
    }

    [Fact]
    public void A_view_that_does_not_call_a_procedure_adds_nothing()
    {
        (string, byte[]) lib = (Folder + "LIB.S", "long f(long p) { GetTime(p); }"u8.ToArray());
        string include = "#include \"test\\\\lib.s\"";

        Assert.Equal(
            ["0: Number 1"],
            Show("p", ClamiUsageKind.Read, lib, View("A", include, "f(1);"), View("B", include)));
        Assert.Equal(["0: NotCalled p"], Show("p", ClamiUsageKind.Read, lib, View("A", include), View("B", include)));
    }

    [Fact]
    public void Missing_arguments_and_empty_ones_are_told_apart()
    {
        Assert.Equal(
            ["0: Number 1, Unknown f()"],
            Show("q", ClamiUsageKind.Read, View("A", "long f(long p, long q) { GetTime(q); }", "f(2,);", "f();")));
    }

    [Fact]
    public void A_very_long_expression_does_not_exhaust_the_stack()
    {
        Assert.Equal(
            "Number 1", Shown(["long a = 1;", "a = a", .. Enumerable.Repeat("+ a", 50_000), ";", "show(a);"]));
    }

    [Fact]
    public void Addresses_kept_in_an_array_or_returned_are_followed()
    {
        Assert.Equal(
            "Number 1, Number 7",
            Shown("long a = 1;", "long t[2] = { &a, 0 };", "plong p = t[0];", "p[0] = 7;", "show(a);"));
        Assert.Equal(
            "Number 1, Number 7",
            Shown("long a = 1;", "long f() { return &a; }", "plong p = f();", "p[0] = 7;", "show(a);"));
        Assert.Equal(
            "Number 1, Number 7",
            Shown(
                "long a = 1;",
                "long t[2] = { &a, 0 };",
                "long f(plong q) { plong p = q[0]; p[0] = 7; }",
                "f(t);",
                "show(a);"));
    }

    [Theory]
    [InlineData("plong p = 4096; show(p[0]);", "Unknown p[0]")]
    [InlineData("long f() { return f(); } show(f());", "Unknown f()")]
    public void A_value_without_a_source_is_unknown(string code, string expected) =>
        Assert.Equal(expected, Shown(code));

    [Fact]
    public void Steps_of_a_pointer_are_no_sources_of_the_memory()
    {
        Assert.Equal("Number 4", Shown("long a = 4;", "plong p = NULL;", "p = &a;", "p++;", "show(p[0]);"));
    }

    [Fact]
    public void Functions_set_only_the_arguments_they_write()
    {
        string[] lines = ["char buf[9] = \"12\";", "long b;", "sscanf(buf, \"%d\", &b);", "str_ReadLong(buf, &b);"];

        Assert.Equal("Text \"12\"", Shown([.. lines, "show(buf);"]));
        Assert.Equal("Game sscanf(buf, \"%d\", &b), Game str_ReadLong(buf, &b)", Shown([.. lines, "show(b);"]));
    }

    [Fact]
    public void Steps_through_a_pointer_are_followed()
    {
        Assert.Equal("Number p[0]++", Shown("long f(plong p) { p[0]++; }", "long a;", "f(&a);", "show(a);"));
    }

    [Theory]
    [InlineData("strcpy(p++, \"x\");", "Text \"x\"")]
    [InlineData("pchar q = ++p; q[0] = 5;", "Number 5")]
    [InlineData("pchar q; q = (p += 4); q[0] = 5;", "Number 5")]
    [InlineData("pchar q = p + 4; q[0] = 5;", "Number 5")]
    [InlineData("p = str_SkipTokens(b, 1); p[0] = 5;", "Number 5")]
    [InlineData("strcpy(strstri(b, \"x\"), \"y\");", "Text \"y\"")]
    public void Moved_addresses_are_followed(string code, string expected) =>
        Assert.Equal(expected, Shown("char b[9]; pchar p; p = b;", code, "show(b);"));

    [Fact]
    public void The_result_of_a_text_function_is_its_first_argument()
    {
        Assert.Equal(
            "Text \"x\", ComposedText strcat(strcpy(b, \"x\"), \"y\")",
            Shown("char b[9];", "strcat(strcpy(b, \"x\"), \"y\");", "show(b);"));
        Assert.Equal("Text \"one two\"", Shown("show(str_SkipTokens(\"one two\", 1));"));
        Assert.Equal("Game memset(b, 0, 9)", Shown("char b[9];", "memset(b, 0, 9);", "show(b);"));
    }

    [Fact]
    public void An_address_stored_through_a_pointer_is_reported()
    {
        Assert.Equal(
            "Unknown p[0] = v",
            Shown("long set(plong p, long v) { p[0] = v; }", "long a; plong q;", "set(&q, &a);", "q[0] = 5;",
            "show(a);"));
    }

    [Fact]
    public void A_file_included_twice_in_a_view_keeps_both_meanings()
    {
        (string, byte[]) lib = (Folder + "LIB.S", "GetTime(x);"u8.ToArray());
        string include = "#include \"test\\\\lib.s\"";

        Assert.Equal(
            ["1: Number 1, Number 2"],
            Show("GetTime", ClamiUsageKind.Call, lib, View(
                "A", "long f() { long x = 1;", include, "}", "long g() { long x = 2;", include, "}")));
        Assert.Equal(
            ["0: Number 1", "0: Number 2"],
            Show("x", ClamiUsageKind.Read, lib, View(
                "A", "long f() { long x = 1;", include, "}", "long g() { long x = 2;", include, "}")).Order());
    }

    [Fact]
    public void A_long_chain_of_calls_does_not_exhaust_the_stack()
    {
        IEnumerable<string> chain = Enumerable.Range(0, 5000).Select(i => $"long f{i}(plong p) {{ f{i + 1}(p); }}");

        Assert.Equal("NotSet a", Shown(["long a;", .. chain, "f0(&a);", "show(a);"]));
    }

    [Fact]
    public void Static_names_layers_and_objects_are_followed()
    {
        Assert.Equal("Number 1, Number 2", Shown("long f() { static long a = 1; show(a); a = 2; }"));
        Assert.Equal(
            ["0: Number 1, Number 2, Number 3"],
            Show(
                "a",
                ClamiUsageKind.Read,
                (Folder + "A.SLB", SlbSample.Bytes(SlbSample.View(
                    SlbSample.Graphic("Box", SlbSample.Code("{ a = 1; }")),
                    enter: SlbSample.FCode("long a = 2;", "GetTime(a);"),
                    overlay: Folder + " b.slb"))),
                (Folder + "B.SLB", SlbSample.Bytes(SlbSample.View([], loop: SlbSample.Code("a = 3;"))))).Take(1));
    }

    [Fact]
    public void All_definitions_of_a_procedure_count()
    {
        Assert.Equal("Number 1, Number 2", Shown("long f() { return 1; }", "long f() { return 2; }", "show(f());"));
    }
}
