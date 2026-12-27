using System.Reflection;
using System.Text.RegularExpressions;
using OpenSquadron.Core.Formats.Clami.Symbols;

namespace OpenSquadron.Core.Tests.Formats.Clami.Symbols;

/// <summary>
/// <see cref="ClamiBuiltins"/> against the tables in the engine's source. Skipped when there is no OpenSquadron
/// checkout (<c>OpenSquadronRoot</c>).
/// </summary>
public partial class ClamiBuiltinsTests
{
    private const string Folder = "src/libs/roguepc/game/game/src";

    private static string Source(string file)
    {
        string root = typeof(ClamiBuiltinsTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "OpenSquadronRoot").Value!;
        string path = Path.Combine(root, Folder, file);
        if (!File.Exists(path))
        {
            Assert.Skip("No OpenSquadron checkout; the tables are not compared.");
        }

        return File.ReadAllText(path);
    }

    [Fact]
    public void Functions_are_those_of_the_engine()
    {
        string[] names = [.. FunctionRow().Matches(Source("game_builtins.c")).Select(m => m.Groups[1].Value)];

        Assert.NotEmpty(names);
        Assert.Equal(names.Order(StringComparer.Ordinal), ClamiBuiltins.Functions.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Constants_are_those_of_the_engine()
    {
        string source = Source("game_builtins.c") + Source("game_module_consts.c");
        string[] names = [.. ConstantRow().Matches(source).Select(m => m.Groups[1].Value)];

        Assert.NotEmpty(names);
        Assert.Equal(names.Order(StringComparer.Ordinal), ClamiBuiltins.Constants.Order(StringComparer.Ordinal));
    }

    [GeneratedRegex("""^\s*\{\s*"(\w+)",\s*\(void""", RegexOptions.Multiline)]
    private static partial Regex FunctionRow();

    [GeneratedRegex("""^\s*\{\s*"(\w+)",\s*-?\d""", RegexOptions.Multiline)]
    private static partial Regex ConstantRow();
}
