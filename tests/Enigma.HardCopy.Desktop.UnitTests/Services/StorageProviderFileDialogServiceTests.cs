using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Services;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests.Services;

/// <summary>
/// What the pickers are asked for, and what comes back of a choice or a dismissal.
/// </summary>
public sealed class StorageProviderFileDialogServiceTests
{
    private readonly FakeLibraryFileDialogService _library = new();

    [Fact]
    public async Task TheFileToBackUp_IsOneFileOfAnyType()
    {
        _library.FilesToOpen = [new FakeStorageFile("secret.key")];

        IPickedFile? file = await Create().ChooseFileToBackUpAsync();

        Assert.Equal("secret.key", file?.Name);
        Assert.Equal(Strings.DialogChooseFileTitle, _library.OpenOptions?.Title);
        Assert.False(_library.OpenOptions?.AllowMultiple);
        Assert.Null(_library.OpenOptions?.FileTypeFilter);
    }

    [Fact]
    public async Task TheImages_AreSeveral_AndTheFilterLeavesAWayOut()
    {
        _library.FilesToOpen = [new FakeStorageFile("page1.png"), new FakeStorageFile("page2.png")];

        IReadOnlyList<IPickedFile> images = await Create().ChooseImagesAsync();

        Assert.Equal(["page1.png", "page2.png"], images.Select(image => image.Name));
        Assert.True(_library.OpenOptions?.AllowMultiple);
        IReadOnlyList<FilePickerFileType> filters = Assert.IsAssignableFrom<IReadOnlyList<FilePickerFileType>>(
            _library.OpenOptions?.FileTypeFilter);
        Assert.Contains("*.jpg", filters[0].Patterns ?? []);
        Assert.Equal(["*"], filters[^1].Patterns);
    }

    [Fact]
    public async Task ThePdf_GetsItsExtension_AndAsksBeforeOverwriting()
    {
        _library.FileToSave = new FakeStorageFile("backup.pdf");

        ISaveTarget? target = await Create().ChoosePdfDestinationAsync("secret");

        Assert.Equal("backup.pdf", target?.Name);
        Assert.Equal("secret", _library.SaveOptions?.SuggestedFileName);
        Assert.Equal("pdf", _library.SaveOptions?.DefaultExtension);
        Assert.True(_library.SaveOptions?.ShowOverwritePrompt);
    }

    // The recovered file is named by the backup: an extension of ours at its end would make it another file.
    [Fact]
    public async Task TheRecoveredFile_KeepsItsName_AndAsksBeforeOverwriting()
    {
        _library.FileToSave = new FakeStorageFile("secret.key");

        ISaveTarget? target = await Create().ChooseDestinationAsync("secret.key");

        Assert.Equal("secret.key", target?.Name);
        Assert.Equal("secret.key", _library.SaveOptions?.SuggestedFileName);
        Assert.Null(_library.SaveOptions?.DefaultExtension);
        Assert.Null(_library.SaveOptions?.FileTypeChoices);
        Assert.True(_library.SaveOptions?.ShowOverwritePrompt);
    }

    [Fact]
    public async Task ADismissedDialog_IsNoFile()
    {
        StorageProviderFileDialogService service = Create();

        Assert.Null(await service.ChooseFileToBackUpAsync());
        Assert.Empty(await service.ChooseImagesAsync());
        Assert.Null(await service.ChoosePdfDestinationAsync("secret"));
        Assert.Null(await service.ChooseDestinationAsync("secret.key"));
    }

    // What a drop on the recovery page carries.
    [Fact]
    public void Adapt_KeepsTheFiles_AndSkipsTheFolders()
    {
        IStorageItem folder = DispatchProxy.Create<IStorageFolder, UntouchedFolder>();

        Assert.Empty(StorageProviderFile.Adapt(null));
        Assert.Equal(
            ["page.png"],
            StorageProviderFile.Adapt([folder, new FakeStorageFile("page.png").File]).Select(file => file.Name));
    }

    private StorageProviderFileDialogService Create() => new(_library);

    /// <summary>A folder nobody may look into: Avalonia lets no user code implement the interface itself.</summary>
    internal class UntouchedFolder : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            => throw new InvalidOperationException($"{targetMethod?.Name} was called on a folder.");
    }
}
