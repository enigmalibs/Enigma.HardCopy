using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Enigma.HardCopy.Core.UnitTests;

/// <summary>
/// The bounded read, over streams that tell their length and streams that do not.
/// </summary>
public sealed class StreamExtensionsTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(200_000)] // more than one window
    public async Task ReadToEnd_UpToTheLimit_ReturnsEveryByte(int length)
    {
        byte[] content = RecoveryFixtures.Incompressible(length);
        using MemoryStream known = new(content);
        await using UnknownLengthStream unknown = new(content);

        Assert.Equal(content, await known.ReadToEndAsync(length, TestContext.Current.CancellationToken));
        Assert.Equal(content, await unknown.ReadToEndAsync(length, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReadToEnd_AStreamThatSaysItIsTooLong_IsRefusedUnread()
    {
        using MemoryStream stream = new(new byte[11]);

        await Assert.ThrowsAsync<InputTooLargeException>(
            () => stream.ReadToEndAsync(10, TestContext.Current.CancellationToken));

        Assert.Equal(0, stream.Position);
    }

    // What counts is what is left to read, not the length of the whole.
    [Fact]
    public async Task ReadToEnd_StartsAtTheCurrentPosition()
    {
        using MemoryStream stream = new([1, 2, 3, 4]) { Position = 2 };

        Assert.Equal([3, 4], await stream.ReadToEndAsync(2, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReadToEnd_AStreamThatDoesNotSay_IsCounted()
    {
        await using UnknownLengthStream stream = new(new byte[200_000]);

        await Assert.ThrowsAsync<InputTooLargeException>(
            () => stream.ReadToEndAsync(199_999, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReadToEnd_Cancelled_Throws()
    {
        using MemoryStream stream = new([1]);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => stream.ReadToEndAsync(10, new CancellationToken(canceled: true)));
    }

    [Fact]
    public async Task ReadToEnd_BadArguments_Throw()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => ((Stream)null!).ReadToEndAsync(1, TestContext.Current.CancellationToken)); // The null is the test.
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => Stream.Null.ReadToEndAsync(-1, TestContext.Current.CancellationToken));
    }

    /// <summary>A pipe, a device, a provider's stream: no length, no seeking.</summary>
    private sealed class UnknownLengthStream(byte[] content) : MemoryStream(content)
    {
        public override bool CanSeek => false;

        public override long Length => throw new NotSupportedException();
    }
}
