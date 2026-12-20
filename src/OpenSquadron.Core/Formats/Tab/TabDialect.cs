namespace OpenSquadron.Core.Formats.Tab;

/// <summary>
/// Which of the game's two readers a TAB file is for; they differ in escapes and line handling.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/tab.md#entries"/>
public enum TabDialect
{
    /// <summary>
    /// <c>lngm.dat</c>, read by the config module (<c>config_LoadFile_4C8210</c>): C escapes in the whole line.
    /// </summary>
    Config,

    /// <summary>
    /// <c>language.tab</c>, read by Polyglot (<c>polyglot_Load_550E4D</c>): no escapes; VT (0x0B) in a value
    /// becomes LF.
    /// </summary>
    Polyglot,
}
