using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests;

/// <summary>What the application is built with, read from its own dependency file rather than from these tests'.</summary>
public sealed class PublishedDependenciesTests
{
    // The test projects bring the Linux natives themselves, so they pass with an application that cannot start.
    [Fact]
    public void TheNativeSkiaLibraries_HaveTheVersionOfTheManagedOne()
    {
        using JsonDocument dependencies = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Enigma.HardCopy.Desktop.deps.json")));
        string[] libraries = [.. dependencies.RootElement.GetProperty("libraries")
            .EnumerateObject()
            .Select(library => library.Name)
            .Where(name => name.StartsWith("SkiaSharp", StringComparison.Ordinal))];
        string version = Assert.Single(libraries, name => name.StartsWith("SkiaSharp/", StringComparison.Ordinal)).Split('/')[1];

        Assert.Contains($"SkiaSharp.NativeAssets.Linux/{version}", libraries);
        Assert.Contains($"SkiaSharp.NativeAssets.Win32/{version}", libraries);
    }
}
