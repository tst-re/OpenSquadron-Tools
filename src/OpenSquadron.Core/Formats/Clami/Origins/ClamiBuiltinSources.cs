using System.Collections.Frozen;

namespace OpenSquadron.Core.Formats.Clami.Origins;

/// <summary>
/// The builtin functions as sources of values: which arguments they write through, and what kind of value they give.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md#builtin-functions-with-coordinates"/>
internal static class ClamiBuiltinSources
{
    /// <summary>
    /// The first and last argument, from 0, that each function writes through; the others only read their arguments.
    /// </summary>
    private static readonly FrozenDictionary<string, (int First, int Last)> Outputs =
        new Dictionary<string, (int First, int Last)>
        {
            ["GetCheatName"] = (1, 1),
            ["GetGameData"] = (4, 4),
            ["GetResModeInfo"] = (1, 2),
            ["ViewGetNext"] = (0, 1),
            ["ViewGetPrev"] = (0, 1),
            ["ctl_KeyboardScanToString"] = (1, 1),
            ["dbs_FieldGet"] = (1, 1),
            ["dbs_RecordGet"] = (1, 1),
            ["memset"] = (0, 0),
            ["obj_ObjectGetVal"] = (2, 5),
            ["reg_RegistryReadData"] = (1, 1),
            ["reg_RegistryReadString"] = (1, 1),
            ["sprintf"] = (0, 0),
            ["sscanf"] = (2, int.MaxValue),
            ["str_ReadHexLong"] = (1, 1),
            ["str_ReadLine"] = (1, 1),
            ["str_ReadLong"] = (1, 1),
            ["str_ReadToken"] = (1, 1),
            ["strcat"] = (0, 0),
            ["strcpy"] = (0, 0),
        }.ToFrozenDictionary(StringComparer.Ordinal);

    private static readonly FrozenSet<string> BoundsProperties = FrozenSet.ToFrozenSet(
    [
        "GRAPHIC_GETVAL_source_cr", "OBJECT_GETVAL_bounds", "OBJECT_GETVAL_polypoint", "TEXT_GETVAL_text_bottom",
    ], StringComparer.Ordinal);

    /// <summary>
    /// Gets what a function does with the memory an argument points to.
    /// </summary>
    /// <param name="function">The function.</param>
    /// <param name="argument">The index of the argument, from 0.</param>
    public static ClamiBuiltinEffect EffectOf(string function, int argument) =>
        !Outputs.TryGetValue(function, out (int First, int Last) written) ||
        argument < written.First || argument > written.Last
            ? ClamiBuiltinEffect.None
            : function == "strcpy" ? ClamiBuiltinEffect.Copies : ClamiBuiltinEffect.Writes;

    /// <summary>
    /// Returns whether the result of a function is an address in the memory that its first argument points to.
    /// </summary>
    /// <param name="function">The function.</param>
    public static bool ReturnsFirstArgument(string function) => function
        is "memset" or "strcat" or "strcpy" or "strstri" or "str_ReadHexLong" or "str_ReadLine" or "str_ReadLong"
        or "str_ReadToken" or "str_SkipLines" or "str_SkipTokens";

    /// <summary>
    /// Gets the kind of the value a function returns or writes.
    /// </summary>
    /// <param name="function">The function.</param>
    /// <param name="property">The name given as its second argument; null for another expression.</param>
    /// <param name="writes">Whether the value is written through an argument, not returned.</param>
    public static ClamiOriginKind KindOf(string function, string? property, bool writes) => function switch
    {
        "ctl_MouseGetX" or "ctl_MouseGetY" => ClamiOriginKind.Mouse,
        "obj_ObjectGetVal" when writes && property is not null && BoundsProperties.Contains(property) =>
            ClamiOriginKind.ObjectBounds,
        "sprintf" or "strcat" when writes => ClamiOriginKind.ComposedText,
        _ => ClamiOriginKind.Game,
    };
}
