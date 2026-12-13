namespace OpenSquadron.Core.Formats.Bundle;

/// <summary>
/// The variants of a <c>BUNDLE.nnn</c> file that hold a directory.
/// </summary>
public enum BundleKind
{
    /// <summary>The directory (<c>BNHD</c>) and the file data (<c>BNDT</c>).</summary>
    Data,

    /// <summary>
    /// Only the directory; the file data is in the bundle of the same name in the installation source.
    /// </summary>
    DirectoryOnly,
}
