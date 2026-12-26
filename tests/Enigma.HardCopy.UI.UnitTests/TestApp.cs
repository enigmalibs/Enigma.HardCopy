using System;
using Avalonia;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Themes.Fluent;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.UnitTests;
using Xunit;

[assembly: AssemblyFixture(typeof(HeadlessAvaloniaFixture<TestApp>))]

namespace Enigma.HardCopy.UI.UnitTests;

/// <summary>An application with the control library's theme and nothing else, which is all this library relies on.</summary>
public sealed class TestApp : Application
{
    /// <inheritdoc/>
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        Resources.MergedDictionaries.Add(new ResourceInclude(baseUri: null)
        {
            Source = new Uri("avares://Enigma.Avalonia.Desktop/Themes/Fluent.axaml"),
        });
    }
}
