using OpenSquadron.Core.Audio;

namespace OpenSquadron.Core.Tests.Audio;

/// <summary>
/// The condition of tests that play sound with <c>osqaudio.dll</c>. They belong to the collection
/// <see cref="Collection"/>, because the library has one instance for each process and xUnit runs collections in
/// parallel.
/// </summary>
internal static class NativeAudio
{
    /// <summary>
    /// The name of the test collection.
    /// </summary>
    public const string Collection = "osqaudio";

    /// <summary>
    /// Skips the running test when the build found no <c>osqaudio.dll</c>, as in CI.
    /// </summary>
    public static void Require() => Assert.SkipUnless(
        AudioEngine.IsAvailable, "osqaudio.dll is not beside the tests (no Release build of OpenSquadron); skipped.");
}
