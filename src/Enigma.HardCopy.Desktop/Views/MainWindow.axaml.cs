using System;
using Avalonia;
using Avalonia.Data;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.HardCopy.Desktop.ViewModels;

namespace Enigma.HardCopy.Desktop.Views;

/// <summary>
/// The application shell window. Its <see cref="StyledElement.DataContext"/> is supplied by the host
/// container in <see cref="App.OnFrameworkInitializationCompleted"/> — never constructed here.
/// </summary>
public partial class MainWindow : ShellWindow
{
    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();

        // Once, here: the bounds belong to the host and are not reset between dialogs, so no dialog has to restate them.
        DialogHost.DialogMinWidth = 380;
        DialogHost.DialogMaxWidth = 640;
        DialogHost.DialogMaxHeight = 480;
    }

    /// <inheritdoc />
    /// <remarks>
    /// The navigation bar comes with the ViewModel, whose navigation service holds the entries. Given the service, the
    /// shell shows its entries in the bar and its page in the window, and lets go of both when the window closes.
    /// </remarks>
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (DataContext is MainWindowViewModel viewModel && NavigationBar is null)
        {
            this.AddNavigationBar(options =>
            {
                options.Service = viewModel.Navigation;
                options.View.Bind(
                    NavigationView.DisplayModeProperty,
                    CompiledBinding.Create((MainWindowViewModel shell) => shell.Settings.Shell.NavigationBarDisplayMode));
            });

            // After the bar is added, which sets the side once.
            Bind(
                NavigationBarPlacementProperty,
                CompiledBinding.Create((MainWindowViewModel shell) => shell.Settings.Shell.NavigationBarPlacement));
        }
    }
}
