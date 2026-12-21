using System.Text;

namespace OpenSquadron.Core.Tests.Formats.Slb;

/// <summary>
/// Builds synthetic SLB files line by line, in the layout of the format document: a header, the underlay line, the
/// object list, the three view scripts and the overlay line, all lines ending with CR LF. Names and texts are made up.
/// </summary>
internal static class SlbSample
{
    /// <summary>The folder of the views, as the game's paths name it.</summary>
    public const string Folder = @"\SCOUNDREL\DATA\FETT\TEST\";

    /// <summary>A view with one object of each type that the game files use and scripts of every kind.</summary>
    public static string[] Valid() => View(
        [
            .. Graphic("Background", Code("ObjectSetVal(1, 2);")),
            .. Text("Title", ["Plain text", "second line"], FCode("long x;", "x = 0x1F + 017 + 'a';")),
            .. Animation("Spinner", Code()),
        ],
        enter: FCode("#define LIMIT 10", "string s = \"a\\\\b\\n\";", "if (s) { x[1] = (2); }"),
        loop: Code("x++;"),
        exit: Code());

    /// <summary>
    /// Builds a view.
    /// </summary>
    public static string[] View(
        string[] objects,
        string[]? enter = null,
        string[]? loop = null,
        string[]? exit = null,
        string underlay = "",
        string overlay = "",
        int? count = null)
    {
        return
        [
            "SWEETVIEW\t1\t0",
            underlay,
            $"\tOBJLIST {count ?? objects.Count(l => l.StartsWith("\t\tOBJECT ", StringComparison.Ordinal))}",
            .. objects,
            .. enter ?? Code(),
            .. loop ?? Code(),
            .. exit ?? Code(),
            overlay,
        ];
    }

    /// <summary>
    /// Builds the lines of an object record up to its script block, then the script and the type data.
    /// </summary>
    public static string[] Object(string name, string tag, int index, string[] script, string[] typeData) =>
    [
        "\t\tOBJECT " + name,
        $"\t\t\t{tag} {index}",
        "\t\t\t10 20 300 40",
        "\t\t\t0 0 100 0 100 100 0 100",
        "\t\t\t0 261 0 0 0",
        "\t\t\t0 0 ffffffff",
        "\t\t\tffffffff 0",
        "\t\t\t0 0 0 0",
        "\t\t\t",
        "\t\t\t",
        "\t\t\t",
        .. script,
        .. typeData,
    ];

    /// <summary>A GRPH object.</summary>
    public static string[] Graphic(string name, string[] script, string image = "picture.tga") =>
        Object(name, "GRPH", 0, script, GraphicData(image));

    /// <summary>The type data of a GRPH object.</summary>
    public static string[] GraphicData(string image = "picture.tga") =>
    [
        "\t\t\tGRAPHIC",
        "\t\t\t\t0 0 0 0",
        "\t\t\t\t0 0 255 255",
        "\t\t\t\t0 0",
        "\t\t\t\t0 0",
        "\t\t\t\t0 0 0 0",
        "\t\t\t\t",
        "\t\t\t\t",
        "\t\t\t\timages\\",
        "\t\t\t\t" + image,
    ];

    /// <summary>A TEXT object with its text lines.</summary>
    public static string[] Text(string name, string[] text, string[] script, bool tend = true) =>
        Object(name, "TEXT", 1, script, TextData(text, tend));

    /// <summary>The type data of a TEXT object.</summary>
    public static string[] TextData(string[] text, bool tend = true) =>
    [
        "\t\t\tTEXT",
        "\t\t\t\t0 ffff8080 ffffff00 5 5 5 5",
        "\t\t\t\t0 0 255 255 0",
        "\t\t\t\t",
        "\t\t\t\t",
        "\t\t\t\t0 0",
        "\t\t\t   TSTART",
        .. text,
        .. (string[])(tend ? ["\t\t\t   TEND"] : []),
    ];

    /// <summary>An ANIM object.</summary>
    public static string[] Animation(string name, string[] script, string file = "movie.snm") =>
        Object(name, "ANIM", 8, script,
        [
            "\t\t\tANIM",
            "\t\t\t\t1 15 0",
            "\t\t\t\t0 0 0 0 0",
            "\t\t\t\t",
            "\t\t\t\tanims\\",
            "\t\t\t\t" + file,
        ]);

    /// <summary>The type data of each type the game files do not use, by tag, with its type index.</summary>
    public static (string Tag, int Index, string[] Data)[] OtherTypes() =>
    [
        ("FELD", 2, ["\t\t\tFELD", "\t\t\t\t0 20 0", "", ""]),
        ("ARRW", 3, ["\t\t\tAROW", "\t\t\t\t0 1 2", "\t\t\t\t0 255", ""]),
        ("RADO", 4, ["\t\t\t\t0 ffffffff", "\t\t\t\tOn", "\t\t\t\tOff", "", "", "\t\t\t   TSTART", "x = 1;",
            "\t\t\t   TEND"]),
        ("MPND", 5, ["\t\t\t\tNode", "\t\t\t\tAlias", "\t\t\t\t0 ffffffff ffffffff ffffffff", "\t\t\t\t5 0 0", "",
            "", "", "\t\t\t\t2", "\t\t\t\tFirst", "\t\t\t\tSecond"]),
        ("NVMP", 6, ["\t\t\t\t0 0 0", "\t\t\t\t0 1 2 3 4 5", "\t\t\t\t0 0 0 0", "\t\t\t\tmaps\\", "\t\t\t\tmap.slb",
            "\t\t\t\tNode"]),
        ("SCRL", 7, ["\t\t\tSCRL", "\t\t\t\t0 ffffffff 0 1 1 1 1 2", "\t\t\t\t0 0 255 255", "\t\t\t\tdata\\",
            "\t\t\t\tlist.db", "\t\t\t\t0 1"]),
    ];

    /// <summary>A CODE block.</summary>
    public static string[] Code(params string[] lines) =>
        lines.Length == 0 ? ["   CODE 0"] : [$"   CODE {lines.Length} Object Code", .. lines];

    /// <summary>An FCODE block.</summary>
    public static string[] FCode(params string[] lines) =>
        ["   FCODE Object Code", "      FCSTART -----", .. lines, "      FCEND -------"];

    /// <summary>Joins lines with CR LF after each.</summary>
    public static byte[] Bytes(params string[] lines) =>
        Encoding.Latin1.GetBytes(string.Concat(lines.Select(l => l + "\r\n")));
}
