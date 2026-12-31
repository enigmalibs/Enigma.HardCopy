using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.HardCopy.UI.UnitTests.Services;

/// <summary>
/// What is left at the destination after a save: the whole file, or none. Half a key under the right name is the one
/// result nobody would notice until the day it is needed.
/// </summary>
public sealed class StorageProviderSaveTargetTests
{
    private static readonly byte[] _content = [1, 2, 3, 4, 5, 6];

    private readonly RecordingLogger<StorageProviderSaveTarget> _logger = new();

    [Fact]
    public async Task Write_LeavesExactlyTheContent()
    {
        FakeStorageFile file = new("keys.kdbx");

        await WriteAsync(file, TestContext.Current.CancellationToken);

        Assert.Equal(_content, file.Content);
        Assert.Equal(0, file.DeleteCount);
        Assert.False(file.IsOpen);
    }

    [Fact]
    public async Task Write_OverALongerFile_LeavesNoneOfItsTail()
    {
        FakeStorageFile file = new("keys.kdbx", new byte[100]);

        await WriteAsync(file, TestContext.Current.CancellationToken);

        Assert.Equal(_content, file.Content);
    }

    // Whether such a stream opens truncated is up to a phone's document provider. This one does not.
    [Fact]
    public async Task Write_ThatLeavesTheTailOfALongerFile_IsAFailure_AndDeletesIt()
    {
        FakeStorageFile file = new("keys.kdbx", new byte[100]) { CanSeek = false };

        SaveCheckException thrown = await Assert.ThrowsAsync<SaveCheckException>(
            () => WriteAsync(file, TestContext.Current.CancellationToken));

        Assert.False(thrown.IsUnreadable);
        Assert.Null(file.Content);
        Assert.False(file.IsOpen);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(6)]
    [InlineData(3)]
    public async Task Write_ThroughAStreamThatCannotSeek_IsFineWhereNoTailIsLeft(int? previousLength)
    {
        FakeStorageFile file = new("keys.kdbx", previousLength is { } length ? new byte[length] : null) { CanSeek = false };

        await WriteAsync(file, TestContext.Current.CancellationToken);

        Assert.Equal(_content, file.Content);
    }

    // It may be the only good copy, and it may not be: the user has to hear that nobody knows.
    [Fact]
    public async Task Write_OfAFileThatCannotBeReadBack_IsAFailure_ButKeepsTheFile()
    {
        UnauthorizedAccessException failure = new("write-only");
        FakeStorageFile file = new("keys.kdbx") { ReadFailure = failure };

        SaveCheckException thrown = await Assert.ThrowsAsync<SaveCheckException>(
            () => WriteAsync(file, TestContext.Current.CancellationToken));

        Assert.True(thrown.IsUnreadable);
        Assert.Same(failure, thrown.InnerException);
        Assert.Equal(_content, file.Content);
        Assert.Equal(0, file.DeleteCount);
    }

    // More than one read's worth, with the difference at the very end of it.
    [Fact]
    public async Task Write_OfALargeFile_IsCheckedToItsEnd()
    {
        byte[] content = new byte[200_000];
        new Random(1).NextBytes(content);
        FakeStorageFile whole = new("backup.pdf");
        FakeStorageFile longer = new("backup.pdf", new byte[content.Length + 1]) { CanSeek = false };

        await new StorageProviderSaveTarget(whole.File, _logger).WriteAllBytesAsync(content, TestContext.Current.CancellationToken);
        await Assert.ThrowsAsync<SaveCheckException>(
            () => new StorageProviderSaveTarget(longer.File, _logger).WriteAllBytesAsync(content, TestContext.Current.CancellationToken));

        Assert.Equal(content, whole.Content);
        Assert.Null(longer.Content);
    }

    [Fact]
    public async Task Write_ThatFailsPartWay_DeletesTheFile_AndReportsTheFailure()
    {
        IOException failure = new("no space left on device");
        FakeStorageFile file = new("keys.kdbx") { WriteFailure = failure };

        IOException thrown = await Assert.ThrowsAsync<IOException>(
            () => WriteAsync(file, TestContext.Current.CancellationToken));

        Assert.Same(failure, thrown);
        Assert.Null(file.Content);
        Assert.Equal(1, file.DeleteCount);
    }

    [Fact]
    public async Task Write_CancelledOnceTheFileIsOpen_DeletesIt()
    {
        using CancellationTokenSource cancellation = new();
        FakeStorageFile file = new("keys.kdbx", [9, 9, 9]) { Opened = cancellation.Cancel };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => WriteAsync(file, cancellation.Token));

        Assert.Null(file.Content);
    }

    [Fact]
    public async Task Write_CancelledBeforeItStarts_LeavesTheExistingFileAlone()
    {
        FakeStorageFile file = new("keys.kdbx", [9, 9, 9]);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => WriteAsync(file, new CancellationToken(true)));

        Assert.Equal([9, 9, 9], file.Content);
        Assert.Equal(0, file.DeleteCount);
    }

    [Fact]
    public async Task Write_ToAFileThatCannotBeOpened_DeletesNothing()
    {
        UnauthorizedAccessException failure = new("read-only volume");
        FakeStorageFile file = new("keys.kdbx", [9, 9, 9]) { OpenFailure = failure };

        UnauthorizedAccessException thrown = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => WriteAsync(file, TestContext.Current.CancellationToken));

        Assert.Same(failure, thrown);
        Assert.Equal([9, 9, 9], file.Content);
        Assert.Equal(0, file.DeleteCount);
    }

    // The user has to hear that the save failed, not that the cleaning up after it did.
    [Fact]
    public async Task Write_WhenDeletingFailsToo_StillReportsTheWritesFailure()
    {
        IOException failure = new("no space left on device");
        FakeStorageFile file = new("keys.kdbx")
        {
            WriteFailure = failure,
            DeleteFailure = new UnauthorizedAccessException("the provider went away"),
        };

        Assert.Same(
            failure,
            await Assert.ThrowsAsync<IOException>(() => WriteAsync(file, TestContext.Current.CancellationToken)));
    }

    // Half a key stays under the name the user chose, and nobody is told. The log is the one place that says so, without
    // the name: the provider's own message has it.
    [Fact]
    public async Task Write_WhenDeletingFailsToo_LogsTheLeftover_WithoutItsName()
    {
        FakeStorageFile file = new("keys.kdbx")
        {
            WriteFailure = new IOException("no space left on device"),
            DeleteFailure = new UnauthorizedAccessException("keys.kdbx is not yours"),
        };

        await Assert.ThrowsAsync<IOException>(() => WriteAsync(file, TestContext.Current.CancellationToken));

        (LogLevel level, string message) = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Warning, level);
        Assert.Contains(nameof(UnauthorizedAccessException), message);
        Assert.DoesNotContain("keys.kdbx", message);
    }

    [Fact]
    public async Task Write_ThatFailedAndLeftNothing_LogsNothing()
    {
        FakeStorageFile file = new("keys.kdbx") { WriteFailure = new IOException("no space left on device") };

        await Assert.ThrowsAsync<IOException>(() => WriteAsync(file, TestContext.Current.CancellationToken));

        Assert.Empty(_logger.Entries);
    }

    // A path where the file has one; a phone's document provider hands out an address nobody can read.
    [Theory]
    [InlineData("file:///home/user/keys.kdbx", "/home/user/keys.kdbx")]
    [InlineData("content://documents/1", "keys.kdbx")]
    public void Location_IsThePath_OrElseTheName(string address, string expected)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The addresses are a Unix machine's.");
        StorageProviderSaveTarget target = new(new FakeStorageFile("keys.kdbx") { Path = new Uri(address) }.File, _logger);

        Assert.Equal("keys.kdbx", target.Name);
        Assert.Equal(expected, target.Location);
    }

    private Task WriteAsync(FakeStorageFile file, CancellationToken cancellationToken)
        => new StorageProviderSaveTarget(file.File, _logger).WriteAllBytesAsync(_content, cancellationToken);
}
