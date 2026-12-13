namespace OpenSquadron.Core.Tests;

/// <summary>
/// A new, empty folder under the system temporary folder, deleted with its contents on dispose.
/// </summary>
internal sealed class TempFolder : IDisposable
{
    /// <summary>
    /// Creates the folder.
    /// </summary>
    public TempFolder()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "osq-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    /// <summary>Gets the full path of the folder.</summary>
    public string Path { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Directory.Exists(Path))
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}