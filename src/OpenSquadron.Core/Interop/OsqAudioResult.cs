namespace OpenSquadron.Core.Interop;

/// <summary>
/// The results of the functions of <c>osqaudio.dll</c> (<c>enum osqaudio_result</c> in
/// <c>src/api/osqaudio/include/osqaudio.h</c>).
/// </summary>
internal enum OsqAudioResult
{
    /// <summary>
    /// Success (<c>OSQAUDIO_OK</c>).
    /// </summary>
    Ok = 0,

    /// <summary>
    /// An argument is not allowed (<c>OSQAUDIO_ERROR_ARGUMENT</c>).
    /// </summary>
    Argument = 1,

    /// <summary>
    /// The library is not open (<c>OSQAUDIO_ERROR_NOT_OPEN</c>).
    /// </summary>
    NotOpen = 2,

    /// <summary>
    /// The library is open already (<c>OSQAUDIO_ERROR_ALREADY_OPEN</c>).
    /// </summary>
    AlreadyOpen = 3,

    /// <summary>
    /// Out of memory while the library started (<c>OSQAUDIO_ERROR_START</c>).
    /// </summary>
    Start = 4,

    /// <summary>
    /// A block was not mixed (<c>OSQAUDIO_ERROR_RENDER</c>).
    /// </summary>
    Render = 5,

    /// <summary>
    /// No memory for a file or a speech stream (<c>OSQAUDIO_ERROR_MEMORY</c>).
    /// </summary>
    Memory = 6,

    /// <summary>
    /// The files the sound needs are not loaded (<c>OSQAUDIO_ERROR_NOT_LOADED</c>).
    /// </summary>
    NotLoaded = 7,

    /// <summary>
    /// The files hold no such sound (<c>OSQAUDIO_ERROR_NOT_FOUND</c>).
    /// </summary>
    NotFound = 8,

    /// <summary>
    /// <c>proj_SND</c> is refused (<c>OSQAUDIO_ERROR_PROJ</c>).
    /// </summary>
    Proj = 9,

    /// <summary>
    /// <c>pool_SND</c> is refused (<c>OSQAUDIO_ERROR_POOL</c>).
    /// </summary>
    Pool = 10,

    /// <summary>
    /// <c>sdir_SND</c> is refused, or does not fit <c>samp_SND</c> (<c>OSQAUDIO_ERROR_SAMPLES</c>).
    /// </summary>
    Samples = 11,

    /// <summary>
    /// The song is refused (<c>OSQAUDIO_ERROR_SONG</c>).
    /// </summary>
    Song = 12,

    /// <summary>
    /// The speech bank is refused (<c>OSQAUDIO_ERROR_SPEECH</c>).
    /// </summary>
    Speech = 13,
}
