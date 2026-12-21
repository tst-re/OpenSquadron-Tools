namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// The lines of an object record: the fields every object has, and the data of each type as its <c>Load</c> function
/// reads it.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md#type-data"/>
internal static class SlbLayouts
{
    /// <summary>
    /// The longest object name (<c>name[40]</c>).
    /// </summary>
    public const int NameLength = 39;

    /// <summary>
    /// The longest file name of the fields cut to 64 bytes.
    /// </summary>
    public const int FileNameLength = 63;

    /// <summary>
    /// The type tags in the order of the registry, so a tag's position is its type index.
    /// </summary>
    public static readonly string[] Tags = ["GRPH", "TEXT", "FELD", "ARRW", "RADO", "MPND", "NVMP", "SCRL", "ANIM"];

    /// <summary>
    /// Lines 3 to 11 of an object record, read by <c>sobj_ParseObjList_4ED304</c>.
    /// </summary>
    public static readonly SlbLineSpec[] Base =
    [
        SlbLineSpec.Numbers(79, "d rect.x", "d rect.y", "d rect.width", "d rect.height"),
        SlbLineSpec.Numbers(
            79,
            "d quadVerts[0].x",
            "d quadVerts[0].y",
            "d quadVerts[1].x",
            "d quadVerts[1].y",
            "d quadVerts[2].x",
            "d quadVerts[2].y",
            "d quadVerts[3].x",
            "d quadVerts[3].y"),
        SlbLineSpec.Numbers(
            79, "d cursorFrame", "ld stateFlags", "d activateSound", "d rolloverSound", "d unrolloverSound"),
        SlbLineSpec.Numbers(79, "d borderThickness", "d borderSpacing", "lx borderColor"),
        SlbLineSpec.Numbers(79, "lx foreColor", "lx backColor"),
        SlbLineSpec.Numbers(79, "ld startTime", "ld duration", "ld easeIn", "ld easeOut"),
        SlbLineSpec.Trimmed(79, "slaveName", 43),
        SlbLineSpec.Trimmed(79, "gotoBasePath"),
        SlbLineSpec.Trimmed(79, "gotoFileName", FileNameLength),
    ];

    /// <summary>
    /// Gets the type data lines of a type.
    /// </summary>
    public static SlbLineSpec[] TypeData(SlbObjectType type) => type switch
    {
        SlbObjectType.Graphic => Graphic,
        SlbObjectType.Text => Text,
        SlbObjectType.Field => Field,
        SlbObjectType.Arrow => Arrow,
        SlbObjectType.Radio => Radio,
        SlbObjectType.MapNode => MapNode,
        SlbObjectType.NavigationMap => NavigationMap,
        SlbObjectType.ScrollList => ScrollList,
        SlbObjectType.Animation => Animation,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Not an object type."),
    };

    // sgfx_Load_4FF501
    private static readonly SlbLineSpec[] Graphic =
    [
        SlbLineSpec.Skip(79, "GRAPHIC"),
        SlbLineSpec.Numbers(79, "d cropLeft", "d cropTop", "d cropWidth", "d cropHeight"),
        SlbLineSpec.Numbers(79, "d horizSlide", "d vertSlide", "d alphaStart", "d alphaEnd"),
        SlbLineSpec.Numbers(79, "d brightness", "d contrast"),
        SlbLineSpec.Numbers(79, "d transparentColor", "ld renderFlags"),
        SlbLineSpec.Numbers(79, "d animMode", "d animFps", "d fwdLoopDelay", "d revLoopDelay"),
        SlbLineSpec.Skip(79),
        SlbLineSpec.Skip(79),
        SlbLineSpec.Trimmed(79, "altImagePath"),
        SlbLineSpec.Trimmed(79, "imagePath", FileNameLength),
    ];

    // stxt_Load_4FC91D
    private static readonly SlbLineSpec[] Text =
    [
        SlbLineSpec.Skip(79, "TEXT"),
        SlbLineSpec.Numbers(
            199,
            "ld displayFlags",
            "lx linkColor",
            "lx linkHighlightColor",
            "d paddingTop",
            "d paddingBottom",
            "d paddingLeft",
            "d paddingRight"),
        SlbLineSpec.Numbers(79, "d horizSlide", "d vertSlide", "d alphaStart", "d alphaEnd", "d fontId"),
        SlbLineSpec.Trimmed(79, "textPath"),
        SlbLineSpec.Trimmed(79, "textFile", FileNameLength),
        SlbLineSpec.Numbers(79, "d dbLine", "d dbField"),
        SlbLineSpec.Skip(199, "TSTART"),
        SlbLineSpec.TextBlock("text"),
    ];

    // sfld_Load_4FC1B2
    private static readonly SlbLineSpec[] Field =
    [
        SlbLineSpec.Skip(199, "FELD"),
        SlbLineSpec.Numbers(199, "lx flags", "d maxCharCount", "d unk_1E8"),
        SlbLineSpec.Skip(79),
        SlbLineSpec.Skip(79),
    ];

    // sarr_Load_4FB03A
    private static readonly SlbLineSpec[] Arrow =
    [
        SlbLineSpec.Skip(79, "AROW"),
        SlbLineSpec.Numbers(199, "ld animFlags", "d headType", "d directionIndex"),
        SlbLineSpec.Numbers(79, "d alphaStart", "d alphaEnd"),
        SlbLineSpec.Skip(79),
    ];

    // srad_Load_4F9E13
    private static readonly SlbLineSpec[] Radio =
    [
        SlbLineSpec.Numbers(199, "ld unk_210", "lx textColor"),
        SlbLineSpec.Trimmed(79, "onLabel", 20),
        SlbLineSpec.Trimmed(79, "offLabel", 22),
        SlbLineSpec.Skip(79),
        SlbLineSpec.Skip(79),
        SlbLineSpec.Skip(199, "TSTART"),
        SlbLineSpec.TextBlock("scriptText"),
    ];

    // smapn_NodeLoad_4F5EAB
    private static readonly SlbLineSpec[] MapNode =
    [
        SlbLineSpec.Trimmed(199, "nodeName", 49),
        SlbLineSpec.Trimmed(79, "aliasName"),
        SlbLineSpec.Numbers(199, "ld nodeFlags", "lx textColor", "lx circleColor", "lx lineColor"),
        SlbLineSpec.Numbers(79, "d nodeRadius", "d labelOffsetX", "d labelOffsetY"),
        SlbLineSpec.Skip(79),
        SlbLineSpec.Skip(79),
        SlbLineSpec.Skip(79),
        SlbLineSpec.Children("childCount", "childNames", 8),
    ];

    // smapn_MapLoad_4F797E
    private static readonly SlbLineSpec[] NavigationMap =
    [
        SlbLineSpec.Numbers(79, "d viewCenterX", "d viewCenterY", "d unk_358"),
        SlbLineSpec.Numbers(
            79,
            "ld unk_34C",
            "lx textColor",
            "lx hiTextColor",
            "lx nodeColor",
            "lx hiNodeColor",
            "lx linkColor"),
        SlbLineSpec.Numbers(79, "d horizSlide", "d vertSlide", "d alphaStart", "d alphaEnd"),
        SlbLineSpec.Trimmed(79, "mapPath"),
        SlbLineSpec.Trimmed(79, "mapType"),
        SlbLineSpec.Trimmed(79, "currentNodeName"),
    ];

    // sscr_Load_4F3D22
    private static readonly SlbLineSpec[] ScrollList =
    [
        SlbLineSpec.Skip(79, "SCRL"),
        SlbLineSpec.Numbers(
            199,
            "ld displayFlags",
            "lx selectedTextColor",
            "lx selectedFillColor",
            "d paddingTop",
            "d paddingBottom",
            "d paddingLeft",
            "d paddingRight",
            "d lineSpacing"),
        SlbLineSpec.Numbers(79, "d horizSlide", "d vertSlide", "d alphaStart", "d alphaEnd"),
        SlbLineSpec.Trimmed(79, "dbPath"),
        SlbLineSpec.Trimmed(79, "dbFileName"),
        SlbLineSpec.Numbers(79, "d selectedItem", "d displayFieldIndex"),
    ];

    // sanim_Load_4F2E21
    private static readonly SlbLineSpec[] Animation =
    [
        SlbLineSpec.Skip(199, "ANIM"),
        SlbLineSpec.Numbers(199, "lx playFlags", "d fps", "d loopCount"),
        SlbLineSpec.Numbers(79, "ld maxFrameSize", "ld spoolSize", "d offsetX", "d offsetY", "d playOnce"),
        SlbLineSpec.Skip(79),
        SlbLineSpec.Trimmed(79, "animBasePath"),
        SlbLineSpec.Trimmed(79, "animFileName", FileNameLength),
    ];
}
