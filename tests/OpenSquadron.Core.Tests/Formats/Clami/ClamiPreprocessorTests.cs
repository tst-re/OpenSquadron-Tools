using System.Text;
using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Clami;
using OpenSquadron.Core.Formats.Slb;
using OpenSquadron.Core.Tests.Formats.Slb;

namespace OpenSquadron.Core.Tests.Formats.Clami;

/// <summary>
/// <see cref="ClamiPreprocessor"/>: the code it writes for <c>#define</c> and <c>#include</c>, and the directives it
/// cannot carry out, with the inputs of the engine's tests of <c>script_FinalizeCode_50F5D2</c> where they apply.
/// </summary>
public class ClamiPreprocessorTests
{
    private const string ScriptPath = "view.slb";

    private static (string Code, List<SlbDiagnostic> Diagnostics, ClamiText Text) Run(
        string code, params (string Name, string Text)[] files)
    {
        BundleFileSet set = SlbCheckerTests.Files(
            [(@"\SCOUNDREL\DATA\FETT\UNUSED", []), .. files.Select(f => (f.Name, Encoding.Latin1.GetBytes(f.Text)))]);
        var text = new ClamiText();
        int index = text.AddFile(new ClamiSourceFile(ScriptPath, @"\SCOUNDREL\DATA\FETT\VIEW.SLB", -1, null));
        byte[] bytes = Encoding.Latin1.GetBytes(code);
        text.Code.AddRange(bytes);
        text.Origins.AddRange(ClamiText.OriginsOf(bytes, index));
        var diagnostics = new List<SlbDiagnostic>();

        ClamiPreprocessor.Run(text, set, diagnostics);

        return (Encoding.Latin1.GetString([.. text.Code]), diagnostics, text);
    }

    private static string[] Codes(List<SlbDiagnostic> diagnostics) => [.. diagnostics.Select(d => d.Code)];

    [Fact]
    public void Define_becomes_an_assignment()
    {
        (string code, List<SlbDiagnostic> diagnostics, _) = Run("#define MAX 10\r\nx = MAX;\r\n");

        Assert.Empty(diagnostics);
        Assert.Equal("#define MAX=10\r;x = MAX;\r\n", code);
    }

    [Fact]
    public void Define_at_the_end_without_a_line_feed_is_rewritten()
    {
        Assert.Equal("#define A=1", Run("#define A 1").Code);
    }

    [Theory]
    [InlineData("#define NAME\r\nx = 1;\r\n")]
    [InlineData("#define NAME \r\nx = 1;\r\n")]
    [InlineData("#define")]
    public void Define_without_a_value_on_its_line_is_reported(string code)
    {
        Assert.Equal([SlbCodes.DefineWithoutValue], Codes(Run(code).Diagnostics));
    }

    [Fact]
    public void Include_inserts_the_file()
    {
        (string code, List<SlbDiagnostic> diagnostics, _) = Run(
            "#include \"lib\\\\a.s\"\r\nx = 1;\r\n", (@"\SCOUNDREL\DATA\FETT\LIB\A.S", "long a;\0"));

        Assert.Empty(diagnostics);
        Assert.Equal(
            "//$$INCLUDE:#include \"lib\\\\a.s\"\r\nlong a; //$$ENDINC\r\n\r\nx = 1;\r\n",
            code);
    }

    [Fact]
    public void Include_with_angle_brackets_and_nested_includes_are_inserted()
    {
        (string code, List<SlbDiagnostic> diagnostics, _) = Run(
            "#include <a.s>",
            (@"\SCOUNDREL\DATA\FETT\A.S", "#include \"b.s\"\r\n"),
            (@"\SCOUNDREL\DATA\FETT\B.S", "b;\r\n"));

        Assert.Empty(diagnostics);
        Assert.Equal(
            "//$$INCLUDE:#include <a.s>\r\n//$$INCLUDE:#include \"b.s\"\r\nb;\r\n//$$ENDINC\r\n\r\n//$$ENDINC\r\n",
            code);
    }

    [Fact]
    public void Problems_in_an_included_file_name_their_include()
    {
        (_, _, ClamiText text) = Run("x;\r\n#include \"a.s\"\r\n", (@"\SCOUNDREL\DATA\FETT\A.S", "one;\r\ntwo;"));
        int offset = Encoding.Latin1.GetString([.. text.Code]).IndexOf("two", StringComparison.Ordinal);

        SlbDiagnostic diagnostic = text.Diagnostic(SlbSeverity.Error, "X", offset, "Test.");

        Assert.Equal(new SlbLocation("BUNDLE.000/SCOUNDREL/DATA/FETT/A.S", 2, 1), diagnostic.Location);
        Assert.Equal(new SlbLocation(ScriptPath, 2, 1), diagnostic.IncludedFrom);
    }

    [Fact]
    public void Missing_include_is_left_as_it_is()
    {
        (string code, List<SlbDiagnostic> diagnostics, _) = Run("#include \"gone.s\"\r\n");

        Assert.Equal([SlbCodes.IncludeNotFound], Codes(diagnostics));
        Assert.Equal("#include \"gone.s\"\r\n", code);
    }

    [Fact]
    public void Include_of_itself_is_reported_once()
    {
        (_, List<SlbDiagnostic> diagnostics, _) = Run(
            "#include \"a.s\"", (@"\SCOUNDREL\DATA\FETT\A.S", "#include \"a.s\"\r\n"));

        SlbDiagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Equal(SlbCodes.IncludeCycle, diagnostic.Code);
        Assert.Equal("BUNDLE.000/SCOUNDREL/DATA/FETT/A.S", diagnostic.Location.Path);
    }

    [Fact]
    public void Include_path_of_200_characters_is_not_opened()
    {
        Assert.Equal(
            [SlbCodes.IncludePathTooLong],
            Codes(Run($"#include \"{new string('p', 200)}\"\r\n").Diagnostics));
    }

    [Fact]
    public void More_than_32_includes_are_not_opened()
    {
        string code = string.Concat(Enumerable.Repeat("#include \"a.s\"\r\n", 33));

        (_, List<SlbDiagnostic> diagnostics, _) = Run(code, (@"\SCOUNDREL\DATA\FETT\A.S", "a;"));

        Assert.Equal([SlbCodes.TooManyIncludes], Codes(diagnostics));
    }

    [Theory]
    [InlineData("#include rogue.s\r\n#include \"a.s\"")]
    [InlineData("x;\r\n#include \"open.s")]
    [InlineData("#include \"\"")]
    public void Mangled_include_stops_preprocessing(string code)
    {
        (string result, List<SlbDiagnostic> diagnostics, _) = Run(code, (@"\SCOUNDREL\DATA\FETT\A.S", "a;"));

        Assert.Equal([SlbCodes.MangledInclude], Codes(diagnostics));
        Assert.Equal(code, result);
    }

    [Fact]
    public void Include_marker_in_the_code_is_a_warning_and_not_inserted_again()
    {
        string code = "//$$INCLUDE:#include \"a.s\"\r\na;\r\n//$$ENDINC\r\n";

        (string result, List<SlbDiagnostic> diagnostics, _) = Run(code, (@"\SCOUNDREL\DATA\FETT\A.S", "a;"));

        Assert.Equal([SlbCodes.IncludeMarker], Codes(diagnostics));
        Assert.Equal(code, result);
    }

    [Theory]
    [InlineData("// #define OLD 1\r\n", "#define")]
    [InlineData("s = \"#include \\\"a.s\\\"\";", "#include")]
    public void Directive_in_a_comment_or_string_is_a_warning(string code, string directive)
    {
        (_, List<SlbDiagnostic> diagnostics, _) = Run(code, (@"\SCOUNDREL\DATA\FETT\A.S", "a;"));

        SlbDiagnostic warning = Assert.Single(diagnostics, d => d.Code == SlbCodes.DirectiveInText);
        Assert.Contains(directive, warning.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Include_is_not_looked_up_without_names()
    {
        var text = new ClamiText();
        int index = text.AddFile(new ClamiSourceFile(ScriptPath, null, -1, null));
        byte[] bytes = "#include \"a.s\""u8.ToArray();
        text.Code.AddRange(bytes);
        text.Origins.AddRange(ClamiText.OriginsOf(bytes, index));
        var diagnostics = new List<SlbDiagnostic>();

        ClamiPreprocessor.Run(text, new BundleFileSet(), diagnostics);

        Assert.Equal([SlbCodes.NotResolved], Codes(diagnostics));
    }
}
