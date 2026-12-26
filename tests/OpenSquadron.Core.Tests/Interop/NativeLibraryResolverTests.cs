using OpenSquadron.Core.Interop;

namespace OpenSquadron.Core.Tests.Interop;

/// <summary>
/// The messages for a native library that is missing or no library.
/// </summary>
public class NativeLibraryResolverTests
{
    [Fact]
    public void Missing_library_says_how_to_get_it()
    {
        using var folder = new TempFolder();

        NativeLibraryException e = Assert.Throws<NativeLibraryException>(
            () => NativeLibraryResolver.LoadFrom(folder.Path, "osqaudio"));

        Assert.Contains("osqaudio.dll is not beside the program", e.Message, StringComparison.Ordinal);
        Assert.Contains("Build OpenSquadron", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void File_that_is_no_library_is_an_error()
    {
        using var folder = new TempFolder();
        File.WriteAllBytes(Path.Combine(folder.Path, "osqaudio.dll"), [1, 2, 3]);

        NativeLibraryException e = Assert.Throws<NativeLibraryException>(
            () => NativeLibraryResolver.LoadFrom(folder.Path, "osqaudio"));

        Assert.Contains("cannot be loaded", e.Message, StringComparison.Ordinal);
    }
}
