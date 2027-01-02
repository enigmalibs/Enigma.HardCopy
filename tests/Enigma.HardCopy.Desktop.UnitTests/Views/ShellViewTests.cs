using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.Avalonia.Desktop.Services;
using Enigma.HardCopy.Desktop.Hosting;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.Services;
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

    [Fact]
    public async Task TheTitleBar_HasTheIconAndTheTitle_OnTheLeft()
        => await ui.RunAsync(async () =>
        {
            await using ServiceProvider provider = Services();
            MainWindow window = await ShowAsync(provider);

            Image icon = Assert.IsType<Image>(window.TitleBarIcon);
            TextBlock title = window.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == Strings.AppTitle);

            Assert.Equal(new Size(20, 20), icon.Bounds.Size);
            Rect iconPlace = PlaceOf(icon, window);
            Rect titlePlace = PlaceOf(title, window);
            Assert.InRange(iconPlace.Left, 0, 44);
            Assert.InRange(titlePlace.Left, iconPlace.Right, iconPlace.Right + 20);
            Assert.True(titlePlace.Bottom <= window.TitleBarHeight, "The title is not in the title bar.");
            window.Close();
        });

    [Fact]
    public async Task TheTitleBar_HasThemeAboutAndSettings_BeforeTheWindowsOwnButtons()
        => await ui.RunAsync(async () =>
        {
            await using ServiceProvider provider = Services();
            MainWindow window = await ShowAsync(provider);

            provider.GetRequiredService<IThemeService>().Apply(AppTheme.Light);
            await window.SettleAsync();

            Button[] buttons = [.. window
                .GetVisualDescendants()
                .OfType<Button>()
                .Where(button => button.IsEffectivelyVisible && PlaceOf(button, window).Bottom <= window.TitleBarHeight)
                .OrderBy(button => PlaceOf(button, window).Left)];
            string[] own = [Strings.TitleBarDarkTheme, Strings.SettingsAboutButton, Strings.NavSettings];
            Assert.Equal([.. own, "Minimize", "Maximize", "Close"], buttons.Select(AutomationProperties.GetName));
            Assert.Equal(own, buttons.Take(3).Select(ToolTip.GetTip));
            Assert.True(PlaceOf(buttons[0], window).Left > window.Bounds.Width / 2);
            provider.GetRequiredService<IThemeService>().Apply(AppTheme.System);
            window.Close();
        });

    [Fact]
    public async Task TheThemeButton_BringsTheOtherTheme_AndTheSettingsPageFollows()
        => await ui.RunAsync(async () =>
        {
            await using ServiceProvider provider = Services();
            MainWindow window = await ShowAsync(provider);
            IThemeService theme = provider.GetRequiredService<IThemeService>();
            theme.Apply(AppTheme.Light);
            await window.SettleAsync();
            Click(window, Strings.NavSettings);
            await window.SettleAsync();
            ComboBox choice = window.GetVisualDescendants().OfType<ComboBox>().First();

            Click(window, Strings.TitleBarDarkTheme);
            await window.SettleAsync();
            Assert.True(theme.IsDark);
            Assert.Same(ThemeOption.For(AppTheme.Dark), choice.SelectedItem);

            Click(window, Strings.TitleBarLightTheme);
            await window.SettleAsync();
            Assert.False(theme.IsDark);
            Assert.Same(ThemeOption.For(AppTheme.Light), choice.SelectedItem);

            theme.Apply(AppTheme.System);
            window.Close();
        });

    [Fact]
    public async Task TheSettingsButton_ShowsTheSettingsPage_AsItsEntryOnTheRailDoes()
        => await ui.RunAsync(async () =>
        {
            await using ServiceProvider provider = Services();
            MainWindow window = await ShowAsync(provider);
            INavigationService navigation = provider.GetRequiredService<INavigationService>();
            navigation.SelectedItem = navigation.Items[0];
            await window.SettleAsync();

            Click(window, Strings.NavSettings);
            await window.SettleAsync();

            Assert.IsType<SettingsView>(window.Content);
            Assert.Same(navigation.FooterItems.Single(), ((NavigationView)window.NavigationBar!).SelectedItem);
            window.Close();
        });

    // Nothing in the title bar may open a second dialog over the first, or leave the page a run belongs to.
    [Fact]
    public async Task TheAboutButton_ShowsTheAboutDialog_AndTheButtonsWaitForIt()
        => await ui.RunAsync(async () =>
        {
            await using ServiceProvider provider = Services();
            MainWindow window = await ShowAsync(provider);
            provider.GetRequiredService<IContentDialogService>().RegisterHost(window.DialogHost);

            Click(window, Strings.SettingsAboutButton);
            await window.SettleAsync();

            Assert.True(window.DialogHost.IsOpen);
            Assert.Single(window.GetVisualDescendants().OfType<AboutView>());
            Assert.All(
                window.GetVisualDescendants().OfType<ShellTitleBarButton>(),
                button => Assert.False(button.IsEffectivelyEnabled));
            window.DialogHost.IsOpen = false;
            window.Close();
        });

    // The shell has more to offer than this application has a use for.
    [Fact]
    public async Task TheWindow_HasItsNavigationOnTheLeft_AndNoOtherBarOrPanel()
        => await ui.RunAsync(async () =>
        {
            await using ServiceProvider provider = Services();
            MainWindow window = await ShowAsync(provider);

            NavigationView rail = Assert.IsType<NavigationView>(window.NavigationBar);
            Assert.Equal(NavigationDisplayMode.SmallIconWithTooltip, rail.DisplayMode);
            Assert.Equal(new Point(0, window.TitleBarHeight), PlaceOf(rail, window).Position);
            Assert.Null(window.MenuBar);
            Assert.Null(window.StatusBar);
            Assert.Null(window.RightPanel);
            window.Close();
        });

    [Fact]
    public async Task TheWindow_StartsAsItsSettingsSay()
        => await ui.RunAsync(async () =>
        {
            await using ServiceProvider provider = Services(new ShellSettings
            {
                ShowIcon = false,
                ShowTitle = false,
                ShowThemeButton = false,
                ShowAboutButton = false,
                ShowSettingsButton = false,
                NavigationSide = NavigationSide.Right,
                NavigationDisplay = NavigationDisplay.LargeIconAndTitle,
                CornerRadius = 0,
            });
            MainWindow window = await ShowAsync(provider);

            NavigationView rail = Assert.IsType<NavigationView>(window.NavigationBar);
            Assert.Equal(NavigationDisplayMode.LargeIconWithTitleBelow, rail.DisplayMode);
            Assert.Equal(window.Bounds.Width, PlaceOf(rail, window).Right);
            Assert.Equal(default, window.CornerRadius);
            Assert.DoesNotContain(window.GetVisualDescendants().OfType<Image>(), image => image.IsEffectivelyVisible);
            Assert.DoesNotContain(Strings.AppTitle, window.VisibleTexts());
            Assert.DoesNotContain(
                window.GetVisualDescendants().OfType<ShellTitleBarButton>(),
                button => button.IsEffectivelyVisible);
            window.Close();
        });

    [Fact]
    public async Task TheWindow_FollowsItsSettings_WhileItRuns()
        => await ui.RunAsync(async () =>
        {
            await using ServiceProvider provider = Services();
            MainWindow window = await ShowAsync(provider);
            ShellSettingsViewModel shell = provider.GetRequiredService<SettingsViewModel>().Shell;
            NavigationView rail = Assert.IsType<NavigationView>(window.NavigationBar);
            TextBlock title = window.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Text == Strings.AppTitle);
            double besideTheIcon = PlaceOf(title, window).Left;

            shell.ShowIcon = false;
            shell.NavigationSide = NavigationSide.Bottom;
            shell.NavigationDisplay = NavigationDisplay.SmallIconAndTitle;
            shell.CornerRadius = 12;
            await window.SettleAsync();

            // The icon leaves no gap behind: the title takes its place.
            Assert.Equal(12, PlaceOf(title, window).Left);
            Assert.Equal(window.Bounds.Height, PlaceOf(rail, window).Bottom);
            Assert.Equal(window.Bounds.Width, PlaceOf(rail, window).Width);
            Assert.Contains(Strings.NavRecover, window.VisibleTexts());
            Assert.Equal(new CornerRadius(12), window.CornerRadius);

            shell.ShowIcon = true;
            shell.NavigationSide = NavigationSide.Left;
            await window.SettleAsync();

            Assert.Equal(besideTheIcon, PlaceOf(title, window).Left);
            Assert.Equal(new Point(0, window.TitleBarHeight), PlaceOf(rail, window).Position);
            window.Close();
        });

    [Fact]
    public async Task TheShellSection_ChangesTheWindow_AndStoresEachChange()
        => await ui.RunAsync(async () =>
        {
            await using ServiceProvider provider = Services();
            MainWindow window = await ShowAsync(provider);
            FakeAppSettingsStore store = Assert.IsType<FakeAppSettingsStore>(provider.GetRequiredService<IAppSettingsStore>());
            Click(window, Strings.NavSettings);
            await window.SettleAsync();
            NavigationView rail = Assert.IsType<NavigationView>(window.NavigationBar);

            Control<ComboBox>(Strings.SettingsNavigationSide).SelectedIndex = (int)NavigationSide.Right;
            Control<ComboBox>(Strings.SettingsNavigationDisplay).SelectedIndex = (int)NavigationDisplay.LargeIcon;
            Control<NumericUpDown>(Strings.SettingsCornerRadius).Value = 10;
            string[] switches =
            [
                Strings.SettingsShowIcon,
                Strings.SettingsShowTitle,
                Strings.SettingsShowThemeButton,
                Strings.SettingsShowAboutButton,
                Strings.SettingsShowSettingsButton,
            ];
            foreach (string name in switches)
            {
                ToggleSwitch toggle = Control<ToggleSwitch>(name);
                Assert.True(toggle.IsChecked);
                toggle.IsChecked = false;
            }

            await window.SettleAsync();

            Assert.Equal(window.Bounds.Width, PlaceOf(rail, window).Right);
            Assert.Equal(NavigationDisplayMode.LargeIconWithTooltip, rail.DisplayMode);
            Assert.Equal(new CornerRadius(10), window.CornerRadius);
            Assert.DoesNotContain(Strings.AppTitle, window.VisibleTexts());
            Assert.DoesNotContain(
                window.GetVisualDescendants().OfType<ShellTitleBarButton>(),
                button => button.IsEffectivelyVisible);

            // The page is still there, and each change was written once, with those before it.
            Assert.IsType<SettingsView>(window.Content);
            Assert.Equal(3 + switches.Length, store.Saved.Count);
            Assert.Equal(
                new ShellSettings
                {
                    ShowIcon = false,
                    ShowTitle = false,
                    ShowThemeButton = false,
                    ShowAboutButton = false,
                    ShowSettingsButton = false,
                    NavigationSide = NavigationSide.Right,
                    NavigationDisplay = NavigationDisplay.LargeIcon,
                    CornerRadius = 10,
                },
                store.Saved[^1].Shell);
            window.Close();

            TControl Control<TControl>(string name)
                where TControl : Control
                => window.GetVisualDescendants().OfType<TControl>().Single(control => AutomationProperties.GetName(control) == name);
        });

    // A question asked during a run must not be under the run's scrim: it is the one that answers to a click.
    [Fact]
    public async Task ADialog_IsOverTheOverlay_AndABannerOverBoth()
        => await ui.RunAsync(async () =>
        {
            await using ServiceProvider provider = Services();
            MainWindow window = await ShowAsync(provider);
            Point centre = new(window.Bounds.Width / 2, (window.Bounds.Height + window.TitleBarHeight) / 2);

            window.OverlayHost.Content = new ProgressOverlayCard { Title = "title" };
            window.OverlayHost.IsOpen = true;
            await window.SettleAsync();
            Assert.Same(window.OverlayHost, HostAt(window, centre));

            window.DialogHost.Title = "question";
            window.DialogHost.Content = new Border { Height = 200 };
            window.DialogHost.PrimaryButtonText = "Yes";
            window.DialogHost.IsOpen = true;
            await window.SettleAsync();
            Assert.Same(window.DialogHost, HostAt(window, centre));

            window.InfoBarHost.Title = "banner";
            window.InfoBarHost.IsOpen = true;
            await window.SettleAsync();
            Assert.Same(window.InfoBarHost, HostAt(window, PlaceOf(Text(window, "banner"), window).Center));
            window.Close();

            static TextBlock Text(Window window, string text)
                => window.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Text == text);

            static Control? HostAt(MainWindow window, Point point) => (window.InputHitTest(point) as Visual)?
                .GetSelfAndVisualAncestors()
                .OfType<Control>()
                .FirstOrDefault(control => control == window.OverlayHost
                    || control == window.DialogHost
                    || control == window.InfoBarHost);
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

    private static ServiceProvider Services(ShellSettings? shell = null)
    {
        ServiceCollection services = [];
        services.AddLogging();
        services.AddEnigmaAvaloniaDesktop();
        services.AddEnigmaHardCopyDesktop();

        // Not the user's own preference file.
        services.AddSingleton<IAppSettingsStore>(new FakeAppSettingsStore(new AppSettings { Shell = shell ?? new ShellSettings() }));

        return services.BuildServiceProvider();
    }

    /// <summary>Clicks a button of the title bar, where a user would.</summary>
    private static void Click(MainWindow window, string name)
    {
        ShellTitleBarButton button = window
            .GetVisualDescendants()
            .OfType<ShellTitleBarButton>()
            .Single(button => AutomationProperties.GetName(button) == name);
        Point centre = PlaceOf(button, window).Center;
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
    }

    private static Rect PlaceOf(Visual visual, Window window)
        => visual.TransformToVisual(window) is { } transform
            ? new Rect(visual.Bounds.Size).TransformToAABB(transform)
            : throw new InvalidOperationException("Not shown.");

    private static async Task<MainWindow> ShowAsync(ServiceProvider provider)
    {
        MainWindow window = provider.GetRequiredService<MainWindow>();
        window.DataContext = provider.GetRequiredService<MainWindowViewModel>();
        await window.ShowAsync();

        return window;
    }
}
