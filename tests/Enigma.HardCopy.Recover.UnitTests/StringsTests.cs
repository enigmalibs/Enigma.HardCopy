using Enigma.HardCopy.Recover.Resources;
using Enigma.HardCopy.TestSupport;
using Xunit;

namespace Enigma.HardCopy.Recover.UnitTests;

/// <summary>
/// Guards the contract between <see cref="Strings"/> and its <c>.resx</c>; see <see cref="StringsContract"/>.
/// </summary>
public sealed class StringsTests
{
    [Fact]
    public void EveryString_Resolves_AndEveryFormatHasAPlaceholder()
        => Assert.Empty(StringsContract.FindProblems(typeof(Strings)));
}
