using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Enigma.Avalonia.Desktop.Services;

namespace Enigma.HardCopy.TestSupport;

/// <summary>
/// The control library's picker service without a window: it hands back the files the test prepared, and keeps what it was
/// asked for.
/// </summary>
public sealed class FakeLibraryFileDialogService : IFileDialogService
{
    /// <summary>Gets or sets the files the user picks to open. None is a dismissed dialog.</summary>
    public IReadOnlyList<FakeStorageFile> FilesToOpen { get; set; } = [];

    /// <summary>Gets or sets the file the user saves to, or <see langword="null"/> for a dismissed dialog.</summary>
    public FakeStorageFile? FileToSave { get; set; }

    /// <summary>Gets the options of the last open dialog.</summary>
    public FilePickerOpenOptions? OpenOptions { get; private set; }

    /// <summary>Gets the options of the last save dialog.</summary>
    public FilePickerSaveOptions? SaveOptions { get; private set; }

    /// <inheritdoc/>
    public IStorageProvider? StorageProvider => null;

    /// <inheritdoc/>
    public void SetStorageProvider(IStorageProvider storageProvider)
        => throw new NotSupportedException("The window's business.");

    /// <inheritdoc/>
    public Task<IReadOnlyList<IStorageFile>> ShowOpenFileDialogAsync(FilePickerOpenOptions options)
    {
        OpenOptions = options;

        return Task.FromResult<IReadOnlyList<IStorageFile>>([.. FilesToOpen.Select(file => file.File)]);
    }

    /// <inheritdoc/>
    public Task<IStorageFile?> ShowSaveFileDialogAsync(FilePickerSaveOptions options)
    {
        SaveOptions = options;

        return Task.FromResult(FileToSave?.File);
    }
}
