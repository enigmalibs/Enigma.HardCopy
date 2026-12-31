using System;
using System.IO;
using Enigma.HardCopy.UI.Resources;
using Enigma.HardCopy.UI.Services;

namespace Enigma.HardCopy.UI;

/// <summary>
/// Says why reading or writing a file failed, in words the user can act on.
/// </summary>
/// <remarks>
/// <see cref="Exception.Message"/> is written for whoever reads the log: English whatever the user's language, with full
/// paths in it, and for an unforeseen exception anything at all. The exception itself goes to the log; the user is told
/// which of a few things happened.
/// </remarks>
public static class FailureMessages
{
    /// <summary>Gets the reason of a failure, worded to follow "… could not be written:".</summary>
    /// <param name="exception">What was thrown.</param>
    /// <returns>The reason, as the end of a sentence.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> is <see langword="null"/>.</exception>
    public static string Describe(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception switch
        {
            SaveCheckException { IsUnreadable: true } => UiStrings.FailureNotChecked,
            SaveCheckException => UiStrings.FailureNotWhole,
            UnauthorizedAccessException => UiStrings.FailureAccessDenied,
            FileNotFoundException or DirectoryNotFoundException or DriveNotFoundException => UiStrings.FailureNotFound,
            IOException { HResult: ErrorCodes.DiskFull or ErrorCodes.HandleDiskFull or ErrorCodes.UnixNoSpace }
                => UiStrings.FailureDiskFull,
            IOException { HResult: ErrorCodes.SharingViolation or ErrorCodes.LockViolation or ErrorCodes.LinuxWouldBlock }
                => UiStrings.FailureInUse,
            _ => UiStrings.FailureUnknown,
        };
    }

    /// <summary>
    /// What <see cref="Exception.HResult"/> holds where .NET has no exception type for the failure: a Win32 error as an
    /// HRESULT, or the bare errno elsewhere. The two cannot be mistaken for each other.
    /// </summary>
    private static class ErrorCodes
    {
        internal const int HandleDiskFull = unchecked((int)0x80070027);
        internal const int DiskFull = unchecked((int)0x80070070);
        internal const int SharingViolation = unchecked((int)0x80070020);
        internal const int LockViolation = unchecked((int)0x80070021);

        /// <summary>ENOSPC.</summary>
        internal const int UnixNoSpace = 28;

        /// <summary>EWOULDBLOCK: .NET takes a lock on each file it opens, and somebody else has it.</summary>
        internal const int LinuxWouldBlock = 11;
    }
}
