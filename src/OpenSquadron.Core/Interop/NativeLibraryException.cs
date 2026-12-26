namespace OpenSquadron.Core.Interop;

/// <summary>
/// A native library cannot be used: it is missing, has another version, or reports an error that does not come from
/// the caller's data. The message says what to do.
/// </summary>
public sealed class NativeLibraryException : Exception
{
    /// <summary>
    /// Creates the exception.
    /// </summary>
    public NativeLibraryException()
    {
    }

    /// <summary>
    /// Creates the exception with a message.
    /// </summary>
    /// <param name="message">The problem and what to do about it.</param>
    public NativeLibraryException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Creates the exception with a message and its cause.
    /// </summary>
    /// <param name="message">The problem and what to do about it.</param>
    /// <param name="innerException">The cause.</param>
    public NativeLibraryException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
