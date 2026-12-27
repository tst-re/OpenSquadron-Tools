using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Clami.Symbols;
using OpenSquadron.Core.Formats.Slb;
using OpenSquadron.Core.Tests.Formats.Slb;

namespace OpenSquadron.Core.Tests.Formats.Clami;

/// <summary>
/// The parser, the checker and the symbols on the example scripts that the unit test <c>test_clami</c> of OpenSquadron
/// runs in the engine. <c>examples.txt</c> is a copy of its file and describes the format; a new example goes there
/// first.
/// </summary>
public partial class ClamiExamplesTests
{
    private const string EnginePath = "src/tests/clami/examples.txt";

    /// <summary>
    /// The starts of the messages about errors that only the run of a script shows; the checker does not look for them.
    /// </summary>
    private static readonly string[] RunTimeMessages =
    [
        "Attempted divide-by-zero.",
        "Array Index out of bounds.",
        "Error calling function",
        "Pointer variable expected.",
        "Received wrong number of parameters.",
        "Unknown operand",
        "Variable Unknown.",
        "variable_alloc()",
        "variable_getval()",
        "variable_setval()",
    ];

    private static readonly IReadOnlyDictionary<string, Example> Examples =
        Read(CopiedText()).ToDictionary(e => e.Title, StringComparer.Ordinal);

    /// <summary>Gets the titles of the examples.</summary>
    public static TheoryData<string> Titles => [.. Examples.Keys];

    [Theory]
    [MemberData(nameof(Titles))]
    public void The_checker_reports_the_codes_of_the_example(string title)
    {
        Example example = Examples[title];

        Assert.Equal(example.Codes, Check(example).Select(d => d.Code).Distinct().Order(StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Titles))]
    public void The_checker_reports_an_error_where_the_engine_does(string title)
    {
        Example example = Examples[title];
        bool hasError = Check(example).Any(d => d.Severity == SlbSeverity.Error);

        if (hasError)
        {
            Assert.NotEqual("", example.Message);
        }
        else if (example.Message.Length > 0)
        {
            Assert.True(
                RunTimeMessages.Any(m => example.Message.StartsWith(m, StringComparison.Ordinal)) ||
                    example.Codes.Length > 0,
                $"The engine reports '{example.Message}', the checker nothing.");
        }
    }

    [Theory]
    [MemberData(nameof(Titles))]
    public void A_name_is_unknown_where_the_engine_does_not_find_it(string title)
    {
        Example example = Examples[title];
        if (Check(example).Any(d => d.Severity == SlbSeverity.Error))
        {
            // The engine ends such a script before it looks for the names behind the error.
            return;
        }

        string[][] scripts = [.. example.Scripts.Select(s => SlbSample.FCode(s.Split('\n')))];
        string[] view = SlbSample.View(
            [], enter: scripts[0], loop: scripts.ElementAtOrDefault(1), exit: scripts.ElementAtOrDefault(2));
        ClamiSymbolIndex index = ClamiSymbolIndex.Build(SlbViewSet.Load(
            SlbCheckerTests.Files((SlbSample.Folder + "A.SLB", SlbSample.Bytes(view))), [SlbSample.Folder + "A.SLB"]));

        // The engine test adds the function emit; the game has none.
        Assert.Equal(
            UnknownName().Matches(example.Message).Select(m => m.Groups[1].Value),
            index.Symbols.Where(s => s.Kind == ClamiSymbolKind.Unknown && s.Name != "emit").Select(s => s.Name));
    }

    [Fact]
    public void The_copy_equals_the_file_of_the_engine()
    {
        string root = typeof(ClamiExamplesTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "OpenSquadronRoot").Value!;
        string path = Path.Combine(root, EnginePath);
        if (!File.Exists(path))
        {
            Assert.Skip("No OpenSquadron checkout with the examples; the copy is not compared.");
        }

        Assert.Equal(Normalize(File.ReadAllText(path)), CopiedText());
    }

    private static List<SlbDiagnostic> Check(Example example)
    {
        const string Name = SlbSample.Folder + "MAIN.S";
        var diagnostics = new List<SlbDiagnostic>();
        foreach (string script in example.Scripts)
        {
            BundleFileSet files = SlbCheckerTests.Files((Name, Encoding.Latin1.GetBytes(script)));
            diagnostics.AddRange(new SlbChecker(files).Check(files.Find(Name)!).Diagnostics);
        }

        return diagnostics;
    }

    private static string CopiedText()
    {
        using Stream stream = typeof(ClamiExamplesTests).Assembly.GetManifestResourceStream("clami-examples.txt")!;
        using var reader = new StreamReader(stream);
        return Normalize(reader.ReadToEnd());
    }

    private static string Normalize(string text) => text.ReplaceLineEndings("\n");

    private static IEnumerable<Example> Read(string text)
    {
        foreach (string part in text.Split("\n@ ").Skip(1))
        {
            string[] lines = part.Split('\n');
            string[] code = [.. lines.Skip(1).Where(l => l.Length == 0 || !"%>!?".Contains(l[0]))];
            yield return new Example(
                lines[0],
                string.Join('\n', code).Split("\n+\n"),
                lines.FirstOrDefault(l => l.StartsWith("! ", StringComparison.Ordinal))?[2..] ?? "",
                [
                    .. lines.Where(l => l.StartsWith("? ", StringComparison.Ordinal))
                        .SelectMany(l => l[2..].Split(' ')).Order(StringComparer.Ordinal)
                ]);
        }
    }

    [GeneratedRegex(@"^(?:Unknown operand|Error calling function) '(\w+)'")]
    private static partial Regex UnknownName();

    /// <summary>One example.</summary>
    /// <param name="Title">What it shows.</param>
    /// <param name="Scripts">The scripts of the view.</param>
    /// <param name="Message">The start of the first message of the engine, or an empty string.</param>
    /// <param name="Codes">The codes of the checker, in order.</param>
    private sealed record Example(string Title, string[] Scripts, string Message, string[] Codes);
}
