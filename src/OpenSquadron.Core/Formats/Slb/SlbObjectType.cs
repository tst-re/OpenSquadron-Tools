namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// The object types of SWE, in the order of the engine's registry: the value is the type index of an object record.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md#type-tag-and-index"/>
public enum SlbObjectType
{
    /// <summary>Graphic, tag <c>GRPH</c> (<c>sgfx</c>).</summary>
    Graphic,

    /// <summary>Text, tag <c>TEXT</c> (<c>stxt</c>).</summary>
    Text,

    /// <summary>Text entry field, tag <c>FELD</c> (<c>sfld</c>).</summary>
    Field,

    /// <summary>Arrow, tag <c>ARRW</c> (<c>sarr</c>).</summary>
    Arrow,

    /// <summary>Radio buttons, tag <c>RADO</c> (<c>srad</c>).</summary>
    Radio,

    /// <summary>Map node, tag <c>MPND</c> (<c>smapn</c>).</summary>
    MapNode,

    /// <summary>Navigation map, tag <c>NVMP</c> (<c>smapn</c>).</summary>
    NavigationMap,

    /// <summary>Scroll list, tag <c>SCRL</c> (<c>sscr</c>).</summary>
    ScrollList,

    /// <summary>Animation, tag <c>ANIM</c> (<c>sanim</c>).</summary>
    Animation,
}
