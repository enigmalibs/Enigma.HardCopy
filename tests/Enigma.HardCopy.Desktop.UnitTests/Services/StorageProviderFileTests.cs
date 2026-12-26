using System.IO;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.TestSupport;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests.Services;

/// <summary>
/// The adapter over the platform's file: what it reads, and what it refuses to.
/// </summary>
public sealed class StorageProviderFileTests
{
    [Fact]
    public async Task Read_AFileOfTheAcceptedSize_ReturnsIt()
    {
        StorageProviderFile file = new(new FakeStorageFile("secret.key", [1, 2, 3]).File);

        Assert.Equal([1, 2, 3], await file.ReadAllBytesAsync(3, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Read_ALargerFile_IsRefused()
    {
        StorageProviderFile file = new(new FakeStorageFile("disc.iso", [1, 2, 3]).File);

        await Assert.ThrowsAsync<InputTooLargeException>(
            () => file.ReadAllBytesAsync(2, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Read_AFileThatIsGone_SaysSo()
    {
        StorageProviderFile file = new(new FakeStorageFile("gone.key").File);

        await Assert.ThrowsAnyAsync<IOException>(
            () => file.ReadAllBytesAsync(2, TestContext.Current.CancellationToken));
    }
}
