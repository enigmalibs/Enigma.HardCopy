using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Resources;
using Xunit;

namespace Enigma.HardCopy.UI.UnitTests;

/// <summary>
/// Guards the contract between <see cref="UiStrings"/> and its <c>.resx</c>; see <see cref="StringsContract"/>.
/// </summary>
public sealed class UiStringsTests
{
    [Fact]
    public void EveryString_Resolves_AndEveryFormatHasAPlaceholder()
        => Assert.Empty(StringsContract.FindProblems(typeof(UiStrings)));
}
