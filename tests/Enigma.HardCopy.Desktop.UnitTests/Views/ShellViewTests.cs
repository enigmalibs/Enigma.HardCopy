using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Services;
using Enigma.HardCopy.Desktop.Hosting;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.Settings;
using Enigma.HardCopy.Desktop.UnitTests.TestDoubles;
using Enigma.HardCopy.Desktop.ViewModels;
using Enigma.HardCopy.Desktop.Views;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests.Views;

/// <summary>
/// The window and what is drawn over the pages.
/// </summary>
public sealed class ShellViewTests(HeadlessAvaloniaFixture<TestApp> ui)
{
    [Fact]
    public async Task TheWindow_ShowsEachPage_ThatItsRailLeadsTo()
        => await ui.RunAsync(async () =>
        {
            await using ServiceProvider provider = Services();
            MainWindow window = await ShowAsync(provider);
            INavigationService navigation = provider.GetRequiredService<INavigationService>();

            List<Type?> pages = [];
            foreach (NavigationItem item in navigation.Items.Concat(navigation.FooterItems))
            {
                navigation.SelectedItem = item;
                await window.SettleAsync();
                pages.Add(navigation.CurrentPage?.GetType());
            }

            Assert.Equal([typeof(BackupView), typeof(RecoverView), typeof(SettingsView)], pages);
            Assert.True(window.CountColours() > 1);
            window.Close();
        });

    // The rail shows no names, so each has to be found on hover, anywhere on its cell, and by a screen reader.
    [Fact]
    public async Task TheRail_IsNarrow_AndEachItemStillSaysItsName()
        => await ui.RunAsync(async () =>
        {
            await using ServiceProvider provider = Services();
            MainWindow window = await ShowAsync(provider);
            NavigationView rail = window.GetVisualDescendants().OfType<NavigationView>().Single();
            string[] names = [Strings.NavBackup, Strings.NavRecover, Strings.NavSettings];

            Assert.Equal(44, rail.Bounds.Width);
            Assert.DoesNotContain(rail.GetVisualDescendants().OfType<TextBlock>(), label => label.IsEffectivelyVisible);

            ListBoxItem[] cells = [.. rail
                .GetVisualDescendants()
                .OfType<ListBoxItem>()
                .OrderBy(cell => Position(cell, 0).Y)];
            Assert.Equal(names, cells.Select(cell => ControlAutomationPeer.CreatePeerForElement(cell).GetName()));
            Assert.Equal(names, cells.Select(cell => TipAt(Position(cell, 2))));
            Assert.Equal(names, cells.Select(cell => TipAt(Position(cell, cell.Bounds.Height / 2))));
            window.Close();

            Point Position(ListBoxItem cell, double inset)
                => cell.TranslatePoint(new Point(inset, inset), window) ?? throw new InvalidOperationException("Not shown.");

            object? TipAt(Point point) => (window.InputHitTest(point) as Visual)?
                .GetSelfAndVisualAncestors()
                .OfType<Control>()
                .Select(ToolTip.GetTip)
                .FirstOrDefault(tip => tip is not null);
        });

    // Later children are drawn over earlier ones. A question asked during a run must not be under the run's scrim.
    [Fact]
    public async Task TheHosts_AreDrawnOverThePage_TheDialogOverTheOverlay()
        => await ui.RunAsync(() =>
        {
            MainWindow window = new();

            Panel root = Assert.IsType<Panel>(window.Content);

            Assert.Equal([window.HostOverlay, window.HostDialog, window.HostInfoBar], root.Children.TakeLast(3));
        });

    [Fact]
    public async Task TheAboutView_NamesTheApplication()
        => await ui.RunAsync(async () =>
        {
            AboutViewModel viewModel = new();

            Window window = await new AboutView { DataContext = viewModel }.ShowAsync();

            Assert.True(window.CountColours() > 1);
            Assert.NotEmpty(window.VisibleTexts());
            window.Close();
        });

    [Fact]
    public async Task TheErrorView_SaysWhatWentWrong()
        => await ui.RunAsync(async () =>
        {
            UnhandledErrorViewModel viewModel = new(
                new UnhandledErrorBatch(new IOException("the disk is gone")),
                static _ => Task.CompletedTask);

            Window window = await new UnhandledErrorView { DataContext = viewModel }.ShowAsync();

            Assert.Contains(viewModel.Lead, window.VisibleTexts());
            Assert.Contains(viewModel.Message, window.VisibleTexts());
            Assert.Contains(Strings.UnhandledErrorDetails, window.VisibleTexts());
            window.Close();
        });

    [Fact]
    public async Task TheProgressCard_OffersACancel_OnlyWhenThereIsOne()
        => await ui.RunAsync(async () =>
        {
            ProgressOverlayCard card = new() { Title = "title", Message = "stage" };
            Window window = await card.ShowAsync();
            Assert.Equal(["title", "stage"], window.VisibleTexts());

            card.CancelCommand = new RelayCommand(static () => { });
            await window.SettleAsync();

            Assert.Equal(["title", "stage", Strings.BackupCancel], window.VisibleTexts());
            window.Close();
        });

    private static ServiceProvider Services()
    {
        ServiceCollection services = [];
        services.AddLogging();
        services.AddEnigmaAvaloniaDesktop();
        services.AddEnigmaHardCopyDesktop();

        // Not the user's own preference file.
        services.AddSingleton<IAppSettingsStore>(new FakeAppSettingsStore());

        return services.BuildServiceProvider();
    }

    private static async Task<MainWindow> ShowAsync(ServiceProvider provider)
    {
        MainWindow window = provider.GetRequiredService<MainWindow>();
        window.DataContext = provider.GetRequiredService<MainWindowViewModel>();
        await window.ShowAsync();

        return window;
    }
}
