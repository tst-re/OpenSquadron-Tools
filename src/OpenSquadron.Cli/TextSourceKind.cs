namespace OpenSquadron.Cli;

/// <summary>
/// What an <c>osq text</c> source is.
/// </summary>
internal enum TextSourceKind
{
    /// <summary>
    /// The game folder: <c>DATA\OUT\DATA.HDR</c>, <c>DATA.DAT</c> and an optional <c>LNGM.DAT</c>.
    /// </summary>
    GameFolder,

    /// <summary>
    /// A folder written by <c>osq dat unpack</c>, with the tables in <c>data\</c>, and an optional <c>LNGM.DAT</c>.
    /// </summary>
    UnpackedFolder,

    /// <summary>
    /// One TXT table, for example <c>front_TXT</c>.
    /// </summary>
    TxtFile,

    /// <summary>
    /// One <c>LNGM.DAT</c>; the English texts come from the folder given with <c>--texts</c>.
    /// </summary>
    LngmFile,
}
