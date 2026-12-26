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
}
