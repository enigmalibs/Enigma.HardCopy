using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests.Hosting;

/// <summary>
/// The tests that change something the whole process shares. They run one at a time, after every other test.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ProcessStateCollection
{
    /// <summary>The collection's name.</summary>
    public const string Name = "Process state";
}
