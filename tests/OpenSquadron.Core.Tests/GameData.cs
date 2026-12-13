namespace OpenSquadron.Core.Tests;

/// <summary>
/// The player's game files for data-level tests (trait <c>Category=Data</c>).
/// </summary>
/// <remarks>
/// The environment variable <c>OsqGameExe</c> holds the path to the game executable, as for the OpenSquadron
/// data-level tests; the game folder is its folder. A test that asks for the folder while the variable is not set
/// is skipped, so CI and machines without the game run the synthetic tests only. Game files are only read; output
/// goes to a <see cref="TempFolder"/>.
/// </remarks>
internal static class GameData
{
    /// <summary>The environment variable with the path to the game executable.</summary>
    public const string Variable = "OsqGameExe";

    /// <summary>
    /// Gets the game folder, or skips the running test when <see cref="Variable"/> is not set.
    /// </summary>
    /// <exception cref="FileNotFoundException">The variable names a file that does not exist.</exception>
    public static string Folder
    {
        get
        {
            string? exe = Environment.GetEnvironmentVariable(Variable);
            if (string.IsNullOrWhiteSpace(exe))
            {
                Assert.Skip($"{Variable} is not set; data-level test skipped.");
            }

            exe = Path.GetFullPath(exe);
            if (!File.Exists(exe))
            {
                throw new FileNotFoundException($"{Variable} names a file that does not exist.", exe);
            }

            return Path.GetDirectoryName(exe)!;
        }
    }

    /// <summary>
    /// Gets the path of a file or folder under the game folder, or skips the test as <see cref="Folder"/> does.
    /// </summary>
    /// <param name="parts">Path parts relative to the game folder, for example <c>DATA</c>, <c>OUT</c>.</param>
    public static string GetPath(params string[] parts) => Path.Combine([Folder, .. parts]);
}
