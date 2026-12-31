using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Enigma.HardCopy.Recover.Resources;
using Enigma.HardCopy.Recover.Services;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.HardCopy.Recover.UnitTests.Services;

/// <summary>What Android's document picker is asked for, and what comes back.</summary>
public sealed class StorageProviderRecoveredFileSaverTests
{
    private readonly FakeLibraryFileDialogService _library = new();

    // Android appends an extension that fits the type it is given. For bytes of any kind it leaves the name alone.
    [Fact]
    public async Task TheFile_KeepsItsName_AndAsksBeforeOverwriting()
    {
        _library.FileToSave = new FakeStorageFile("secret.key");

        ISaveTarget? target = await new StorageProviderRecoveredFileSaver(_library, NullLogger<StorageProviderSaveTarget>.Instance).ChooseDestinationAsync(
            "secret.key",
            TestContext.Current.CancellationToken);

        Assert.Equal("secret.key", target?.Name);
        Assert.Equal(Strings.SavePickerTitle, _library.SaveOptions?.Title);
        Assert.Equal("secret.key", _library.SaveOptions?.SuggestedFileName);
        Assert.Null(_library.SaveOptions?.DefaultExtension);
        Assert.True(_library.SaveOptions?.ShowOverwritePrompt);
        FilePickerFileType type = Assert.Single(_library.SaveOptions?.FileTypeChoices ?? []);
        Assert.Equal(["application/octet-stream"], type.MimeTypes);
    }

    [Fact]
    public async Task ADismissedPicker_IsNoDestination()
        => Assert.Null(await new StorageProviderRecoveredFileSaver(_library, NullLogger<StorageProviderSaveTarget>.Instance).ChooseDestinationAsync(
            "secret.key",
            TestContext.Current.CancellationToken));

    [Fact]
    public async Task ACancelledToken_ShowsNoPicker()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new StorageProviderRecoveredFileSaver(_library, NullLogger<StorageProviderSaveTarget>.Instance).ChooseDestinationAsync(
                "secret.key",
                new CancellationToken(canceled: true)));

        Assert.Null(_library.SaveOptions);
    }
}
