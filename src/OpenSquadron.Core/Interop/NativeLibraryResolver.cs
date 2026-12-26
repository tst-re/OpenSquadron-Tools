using System.Reflection;
using System.Runtime.InteropServices;

namespace OpenSquadron.Core.Interop;

/// <summary>
/// Loads the native libraries of OpenSquadron for the P/Invoke declarations of this assembly.
/// </summary>
/// <remarks>
/// The libraries lie beside the program: the build copies them there from the OpenSquadron checkout
/// (<c>OpenSquadron.Core.csproj</c>). No other folder is searched, so a library of the same name elsewhere on the
/// computer is never loaded.
/// </remarks>
internal static class NativeLibraryResolver
{
    private static readonly Lock Gate = new();
    private static readonly Dictionary<string, nint> Loaded = [];
    private static bool registered;

    /// <summary>
    /// Loads a library, so that the declarations that name it can be called. Does nothing when it is loaded.
    /// </summary>
    /// <param name="name">Name of the library without <c>.dll</c>.</param>
    /// <exception cref="NativeLibraryException">The library is missing or cannot be loaded.</exception>
    public static void Load(string name)
    {
        lock (Gate)
        {
            if (!registered)
            {
                NativeLibrary.SetDllImportResolver(typeof(NativeLibraryResolver).Assembly, Resolve);
                registered = true;
            }

            if (!Loaded.ContainsKey(name))
            {
                Loaded.Add(name, LoadFrom(AppContext.BaseDirectory, name));
            }
        }
    }

    /// <summary>
    /// Tells whether a library lies beside the program.
    /// </summary>
    /// <param name="name">Name of the library without <c>.dll</c>.</param>
    public static bool Exists(string name) => File.Exists(GetPath(AppContext.BaseDirectory, name));

    /// <summary>
    /// Loads a library from a folder.
    /// </summary>
    /// <param name="folder">The folder of the library.</param>
    /// <param name="name">Its name without <c>.dll</c>.</param>
    /// <returns>The handle of the library.</returns>
    /// <exception cref="NativeLibraryException">The library is missing or cannot be loaded.</exception>
    internal static nint LoadFrom(string folder, string name)
    {
        string path = GetPath(folder, name);
        if (!File.Exists(path))
        {
            throw new NativeLibraryException(
                $"{name}.dll is not beside the program. Build OpenSquadron (Release, Win32), then build the tools " +
                "again: the build copies it. OpenSquadronRoot names the OpenSquadron folder when it is not beside " +
                "the one of the tools.");
        }

        try
        {
            return NativeLibrary.Load(path);
        }
        catch (Exception e) when (e is BadImageFormatException or DllNotFoundException)
        {
            throw new NativeLibraryException(
                $"{name}.dll cannot be loaded into this {RuntimeInformation.ProcessArchitecture} process: " +
                e.Message, e);
        }
    }

    private static string GetPath(string folder, string name) => Path.Combine(folder, name + ".dll");

    private static nint Resolve(string name, Assembly assembly, DllImportSearchPath? searchPath)
    {
        lock (Gate)
        {
            // 0 hands other libraries, those of Windows, to the default search.
            return Loaded.GetValueOrDefault(name);
        }
    }
}
