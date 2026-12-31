using System;
using System.IO;
using Enigma.HardCopy.UI.Resources;
using Enigma.HardCopy.UI.Services;
using Xunit;

namespace Enigma.HardCopy.UI.UnitTests;

/// <summary>
/// What the user is told when a file cannot be read or written. Where the system can be made to fail, it is.
/// </summary>
public sealed class FailureMessagesTests
{
    [Theory]
    [InlineData(0x80070070)] // ERROR_DISK_FULL
    [InlineData(0x80070027)] // ERROR_HANDLE_DISK_FULL
    [InlineData(28)]         // ENOSPC
    public void AFullDisk_IsSaidToBeFull_OnEverySystem(uint code)
        => Assert.Equal(UiStrings.FailureDiskFull, FailureMessages.Describe(Failure(code)));

    [Theory]
    [InlineData(0x80070020)] // ERROR_SHARING_VIOLATION
    [InlineData(0x80070021)] // ERROR_LOCK_VIOLATION
    [InlineData(11)]         // EWOULDBLOCK
    public void AFileInUse_IsSaidToBeInUse_OnEverySystem(uint code)
        => Assert.Equal(UiStrings.FailureInUse, FailureMessages.Describe(Failure(code)));

    [Fact]
    public void ADeviceThatIsAlwaysFull_ReadsAsFull()
    {
        Assert.SkipUnless(File.Exists("/dev/full"), "Only Linux has such a device.");
        using FileStream full = new("/dev/full", FileMode.Open, FileAccess.Write, FileShare.ReadWrite, bufferSize: 0);

        IOException failure = Assert.ThrowsAny<IOException>(() => full.Write([1]));

        Assert.Equal(UiStrings.FailureDiskFull, FailureMessages.Describe(failure));
    }

    [Fact]
    public void AFileThatIsOpenElsewhere_ReadsAsInUse()
    {
        string path = Path.GetTempFileName();
        try
        {
            using FileStream first = new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

            IOException failure = Assert.ThrowsAny<IOException>(
                () => new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None).Dispose());

            Assert.Equal(UiStrings.FailureInUse, FailureMessages.Describe(failure));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void AMissingFileOrFolder_ReadsAsNotFound()
    {
        string folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        Assert.Equal(
            UiStrings.FailureNotFound,
            FailureMessages.Describe(Assert.ThrowsAny<IOException>(() => File.ReadAllBytes(folder))));
        Assert.Equal(
            UiStrings.FailureNotFound,
            FailureMessages.Describe(Assert.ThrowsAny<IOException>(() => File.ReadAllBytes(Path.Combine(folder, "a")))));
    }

    [Fact]
    public void ARefusedAccess_ReadsAsDenied()
        => Assert.Equal(
            UiStrings.FailureAccessDenied,
            FailureMessages.Describe(Assert.Throws<UnauthorizedAccessException>(() => File.ReadAllBytes(Path.GetTempPath()))));

    [Fact]
    public void AFileThatDidNotPassItsCheck_SaysWhichWay()
    {
        Assert.Equal(UiStrings.FailureNotWhole, FailureMessages.Describe(new SaveCheckException()));
        Assert.Equal(
            UiStrings.FailureNotChecked,
            FailureMessages.Describe(new SaveCheckException(new UnauthorizedAccessException())));
    }

    [Fact]
    public void AnythingElse_KeepsItsTextToItself()
    {
        Assert.Equal(UiStrings.FailureUnknown, FailureMessages.Describe(new IOException("/home/me/secret: gone")));
        Assert.Equal(UiStrings.FailureUnknown, FailureMessages.Describe(new InvalidOperationException("internal")));
    }

    private static IOException Failure(uint code) => new("the system's own words", unchecked((int)code));
}
