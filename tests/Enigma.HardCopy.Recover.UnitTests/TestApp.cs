using Enigma.HardCopy.Recover.UnitTests;
using Enigma.HardCopy.TestSupport;
using Xunit;

[assembly: AssemblyFixture(typeof(HeadlessAvaloniaFixture<TestApp>))]

namespace Enigma.HardCopy.Recover.UnitTests;

/// <summary>
/// The recovery application's styles and resources, without its container: a test makes what it needs.
/// </summary>
public sealed class TestApp : App
{
    /// <inheritdoc/>
    public override void OnFrameworkInitializationCompleted()
    {
    }
}
