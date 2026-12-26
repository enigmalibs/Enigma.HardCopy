using Enigma.HardCopy.Desktop.UnitTests;
using Enigma.HardCopy.TestSupport;
using Xunit;

[assembly: AssemblyFixture(typeof(HeadlessAvaloniaFixture<TestApp>))]

namespace Enigma.HardCopy.Desktop.UnitTests;

/// <summary>
/// The desktop application's styles and resources, without the host it builds and starts: a test makes what it needs.
/// </summary>
public sealed class TestApp : App
{
    /// <inheritdoc/>
    public override void OnFrameworkInitializationCompleted()
    {
    }
}
