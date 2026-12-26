using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.HardCopy.Core;

/// <summary>
/// Reading a stream that comes from outside.
/// </summary>
public static class StreamExtensions
{
    private const int WindowInBytes = 81_920;

    extension(Stream stream)
    {
        /// <summary>
        /// Reads the stream from its current position to its end, unless there is more than
        /// <paramref name="maxLengthInBytes"/>.
        /// </summary>
        /// <param name="maxLengthInBytes">The most bytes to accept.</param>
        /// <param name="cancellationToken">A token to cancel the read.</param>
        /// <returns>The bytes.</returns>
        /// <remarks>
        /// A stream that knows its length is refused before a byte is read. The length is still only a claim — a device or
        /// a file that is being written has another one by the end — so the bytes are counted as they come, too.
        /// </remarks>
        /// <exception cref="ArgumentNullException">The stream is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxLengthInBytes"/> is negative.</exception>
        /// <exception cref="InputTooLargeException">There is more than <paramref name="maxLengthInBytes"/>.</exception>
        /// <exception cref="IOException">The stream could not be read.</exception>
        /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
        public async Task<byte[]> ReadToEndAsync(int maxLengthInBytes, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(stream);
            ArgumentOutOfRangeException.ThrowIfNegative(maxLengthInBytes);

            if (stream.CanSeek && stream.Length - stream.Position > maxLengthInBytes)
            {
                throw TooLarge(maxLengthInBytes);
            }

            using MemoryStream buffer = new();
            byte[] window = new byte[WindowInBytes];
            int read;
            while ((read = await stream.ReadAsync(window, cancellationToken).ConfigureAwait(false)) > 0)
            {
                if (buffer.Length + read > maxLengthInBytes)
                {
                    throw TooLarge(maxLengthInBytes);
                }

                buffer.Write(window, 0, read);
            }

            return buffer.ToArray();
        }
    }

    private static InputTooLargeException TooLarge(int maxLengthInBytes)
        => new($"The input is longer than the {maxLengthInBytes} bytes that are accepted.");
}
