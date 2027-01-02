using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Styling;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.Desktop.Settings;
using Enigma.HardCopy.TestSupport;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests.Services;

/// <summary>The preference as the application wears it.</summary>
public sealed class ThemeServiceTests(HeadlessAvaloniaFixture<TestApp> ui)
{
    [Fact]
    public async Task Apply_SetsTheVariant_AndSystemFollowsTheSystemAgain()
        => await ui.RunAsync(() =>
        {
            Application application = Assert.IsType<TestApp>(Application.Current);
            ThemeService theme = new(new RecordingLogger<ThemeService>());

            theme.Apply(AppTheme.Dark);
            Assert.Equal(ThemeVariant.Dark, application.ActualThemeVariant);

            theme.Apply(AppTheme.Light);
            Assert.Equal(ThemeVariant.Light, application.ActualThemeVariant);

            theme.Apply(AppTheme.System);
            Assert.Equal(ThemeVariant.Default, application.RequestedThemeVariant);
        });

    [Fact]
    public async Task IsDark_SaysWhatIsOnScreen_AndChangedSaysWhen()
        => await ui.RunAsync(() =>
        {
            ThemeService theme = new(new RecordingLogger<ThemeService>());
            theme.Apply(AppTheme.Light);
            List<bool> seen = [];
            theme.Changed += OnChanged;

            theme.Apply(AppTheme.Dark);
            theme.Apply(AppTheme.Dark);
            theme.Apply(AppTheme.Light);
            theme.Changed -= OnChanged;
            theme.Apply(AppTheme.Dark);

            Assert.Equal([true, false], seen);
            theme.Apply(AppTheme.System);

            void OnChanged(object? sender, EventArgs e) => seen.Add(theme.IsDark);
        });
}
