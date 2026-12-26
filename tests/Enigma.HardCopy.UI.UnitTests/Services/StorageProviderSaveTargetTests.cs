using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Services;
using Xunit;

namespace Enigma.HardCopy.UI.UnitTests.Services;

/// <summary>
/// What is left at the destination after a save: the whole file, or none. Half a key under the right name is the one
/// result nobody would notice until the day it is needed.
/// </summary>
public sealed class StorageProviderSaveTargetTests
{
    private static readonly byte[] _content = [1, 2, 3, 4, 5, 6];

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

    // A path where the file has one; a phone's document provider hands out an address nobody can read.
    [Theory]
    [InlineData("file:///home/user/keys.kdbx", "/home/user/keys.kdbx")]
    [InlineData("content://documents/1", "keys.kdbx")]
    public void Location_IsThePath_OrElseTheName(string address, string expected)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The addresses are a Unix machine's.");
        StorageProviderSaveTarget target = new(new FakeStorageFile("keys.kdbx") { Path = new Uri(address) }.File);

        Assert.Equal("keys.kdbx", target.Name);
        Assert.Equal(expected, target.Location);
    }

    private static Task WriteAsync(FakeStorageFile file, CancellationToken cancellationToken)
        => new StorageProviderSaveTarget(file.File).WriteAllBytesAsync(_content, cancellationToken);
}
