using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;

namespace Enigma.HardCopy.TestSupport;

/// <summary>
/// One of the platform's storage files, in memory, whose every step can be made to fail.
/// </summary>
/// <remarks>
/// Avalonia's reference assembly does not let user code implement <see cref="IStorageFile"/>, so this class holds the
/// behaviour and <see cref="File"/> is a runtime proxy that forwards to it — what a mocking library would do.
/// </remarks>
public sealed class FakeStorageFile
{
    /// <summary>Initializes a new instance of the <see cref="FakeStorageFile"/> class.</summary>
    /// <param name="name">The file's leaf name.</param>
    /// <param name="content">What it holds, or <see langword="null"/> when it does not exist yet.</param>
    public FakeStorageFile(string name, byte[]? content = null)
    {
        Name = name;
        Content = content;

        File = DispatchProxy.Create<IStorageFile, StorageFileProxy>();
        ((StorageFileProxy)File).Owner = this;
    }

    /// <summary>Gets the file as the code under test receives it.</summary>
    public IStorageFile File { get; }

    /// <summary>Gets the file's leaf name.</summary>
    public string Name { get; }

    /// <summary>
    /// Gets or sets where the file is. A document provider's URI by default, which has no local path — set a
    /// <c>file:</c> URI for one that has.
    /// </summary>
    public Uri Path { get; set; } = new("content://documents/1");

    /// <summary>Gets what the file holds, or <see langword="null"/> when it does not exist.</summary>
    public byte[]? Content { get; private set; }

    /// <summary>Gets or sets what opening the file throws.</summary>
    public Exception? OpenFailure { get; set; }

    /// <summary>Gets or sets what writing throws, once half the bytes are in the file.</summary>
    public Exception? WriteFailure { get; set; }

    /// <summary>Gets or sets what opening the file for reading throws, while writing works.</summary>
    public Exception? ReadFailure { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a stream over the file can seek, and so be shortened. One that cannot
    /// writes over the beginning of what is there.
    /// </summary>
    public bool CanSeek { get; set; } = true;

    /// <summary>Gets or sets what deleting the file throws.</summary>
    public Exception? DeleteFailure { get; set; }

    /// <summary>Gets or sets what runs once the file is open for writing.</summary>
    public Action? Opened { get; set; }

    /// <summary>Gets a value indicating whether a stream over the file is still open.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Gets how many times the file was asked to be deleted.</summary>
    public int DeleteCount { get; private set; }

    private Task<Stream> OpenReadAsync()
        => (OpenFailure ?? ReadFailure) is { } failure
            ? Task.FromException<Stream>(failure)
            : Task.FromResult<Stream>(new MemoryStream(Content ?? throw new FileNotFoundException(), writable: false));

    /// <summary>Opens the file with what it held still in it, as a provider is free to do.</summary>
    private Task<Stream> OpenWriteAsync()
    {
        if (OpenFailure is not null)
        {
            return Task.FromException<Stream>(OpenFailure);
        }

        IsOpen = true;
        WriteStream stream = new(this);
        Opened?.Invoke();

        return Task.FromResult<Stream>(stream);
    }

    private Task DeleteAsync()
    {
        DeleteCount++;
        if (IsOpen)
        {
            return Task.FromException(new IOException("The file is in use."));
        }

        if (DeleteFailure is not null)
        {
            return Task.FromException(DeleteFailure);
        }

        Content = null;

        return Task.CompletedTask;
    }

    /// <summary>A stream whose bytes are the file's as soon as they are written.</summary>
    private sealed class WriteStream : MemoryStream
    {
        private readonly FakeStorageFile _file;

        public WriteStream(FakeStorageFile file)
        {
            _file = file;
            Write(file.Content ?? []);
            Position = 0;
        }

        public override bool CanSeek => _file.CanSeek;

        public override void SetLength(long value)
        {
            if (!CanSeek)
            {
                throw new NotSupportedException();
            }

            base.SetLength(value);
        }

        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            bool fails = _file.WriteFailure is not null;
            await base.WriteAsync(fails ? buffer[..(buffer.Length / 2)] : buffer, cancellationToken);
            _file.Content = ToArray();

            if (fails)
            {
                throw _file.WriteFailure!; // Not null: checked above, before the bytes went in.
            }
        }

        protected override void Dispose(bool disposing)
        {
            _file.IsOpen = false;
            _file.Content ??= ToArray();
            base.Dispose(disposing);
        }
    }

    /// <summary>Forwards the members the code under test may use, and refuses the others loudly.</summary>
    internal class StorageFileProxy : DispatchProxy
    {
        internal FakeStorageFile? Owner { get; set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            FakeStorageFile file = Owner ?? throw new InvalidOperationException("The proxy has no file behind it.");

            return targetMethod?.Name switch
            {
                "get_Name" => file.Name,
                "get_Path" => file.Path,
                nameof(IStorageFile.OpenReadAsync) => file.OpenReadAsync(),
                nameof(IStorageFile.OpenWriteAsync) => file.OpenWriteAsync(),
                nameof(IStorageItem.DeleteAsync) => file.DeleteAsync(),
                nameof(IDisposable.Dispose) => null,
                _ => throw new NotSupportedException($"{targetMethod?.Name} is not faked."),
            };
        }
    }
}
