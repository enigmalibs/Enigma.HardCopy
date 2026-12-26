using Xunit;

namespace Enigma.HardCopy.Core.UnitTests;

/// <summary>
/// The limits themselves, at the edge and one past it.
/// </summary>
public sealed class InputLimitsTests
{
    [Theory]
    [InlineData(1, 1, false)]
    [InlineData(15_000, 10_000, false)] // exactly 150 megapixels
    [InlineData(15_001, 10_000, true)]
    [InlineData(9_921, 14_031, false)]  // A4 at 1,200 dpi
    [InlineData(65_536, 65_536, true)]  // zero in 32-bit arithmetic
    public void IsImageTooLarge_CountsThePixels(int width, int height, bool expected)
        => Assert.Equal(expected, InputLimits.IsImageTooLarge(width, height));
}
