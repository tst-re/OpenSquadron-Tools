using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace OpenSquadron.Core.Interop;

/// <summary>
/// The exports of <c>osqaudio.dll</c> that the tools call (<c>src/api/osqaudio/include/osqaudio.h</c>). Call them
/// through <see cref="Audio.AudioEngine"/>, which loads the library and keeps its rules.
/// </summary>
/// <seealso href="https://github.com/tst-re/OpenSquadron/blob/main/docs/api/osqaudio.md">osqaudio</seealso>
internal static partial class OsqAudioApi
{
    /// <summary>
    /// The name of the library without <c>.dll</c>.
    /// </summary>
    public const string Library = "osqaudio";

    /// <summary>
    /// The version of the interface these declarations follow (<c>OSQAUDIO_ABI_VERSION</c>).
    /// </summary>
    public const uint AbiVersion = 2;

    /// <summary>
    /// Channels of a rendered frame (<c>OSQAUDIO_CHANNELS</c>).
    /// </summary>
    public const int Channels = 2;

    /// <summary>
    /// Volume or pan of an effect: the value of the effect table (<c>OSQAUDIO_DEFAULT</c>).
    /// </summary>
    public const uint Default = 255;

    [LibraryImport(Library)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial uint osqaudio_GetAbiVersion();

    [LibraryImport(Library)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial OsqAudioResult osqaudio_Open(uint frequency, out uint blockFrames);

    [LibraryImport(Library)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial OsqAudioResult osqaudio_LoadGroups(
        ReadOnlySpan<byte> proj, uint projSize, ReadOnlySpan<byte> pool, uint poolSize,
        ReadOnlySpan<byte> sdir, uint sdirSize, ReadOnlySpan<byte> samp, uint sampSize, out nint problem);

    [LibraryImport(Library)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial OsqAudioResult osqaudio_LoadSpeech(
        ReadOnlySpan<byte> bank, uint size, out uint entryCount, out nint problem);

    [LibraryImport(Library)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial OsqAudioResult osqaudio_StartSong(
        uint groupId, uint songId, ReadOnlySpan<byte> song, uint size, uint loop, out nint problem);

    [LibraryImport(Library)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial OsqAudioResult osqaudio_StartEffect(uint groupId, uint effectId, uint volume, uint pan);

    [LibraryImport(Library)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial OsqAudioResult osqaudio_StartSpeech(uint index);

    [LibraryImport(Library)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial OsqAudioResult osqaudio_Stop();

    [LibraryImport(Library)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial OsqAudioResult osqaudio_GetStatus(out uint state, out uint loopCount);

    [LibraryImport(Library)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial OsqAudioResult osqaudio_Render(Span<short> samples, uint frameCount);

    [LibraryImport(Library)]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    internal static partial OsqAudioResult osqaudio_Close();
}
