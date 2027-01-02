using System;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.Desktop.Settings;
using Enigma.HardCopy.Desktop.ViewModels;
using Enigma.HardCopy.Desktop.Views;
using Enigma.HardCopy.UI.Recovery;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using LibraryFileDialogs = Enigma.Avalonia.Desktop.Services.IFileDialogService;
using LibraryNavigation = Enigma.Avalonia.Desktop.Services.INavigationService;

namespace Enigma.HardCopy.Desktop.Hosting;

/// <summary>
/// Registers everything the application itself resolves.
/// </summary>
/// <remarks>
/// It is an extension rather than a private method on <see cref="App"/> so that a test can assert the wiring
/// without standing up Avalonia: the lifetimes here are load-bearing, and getting one wrong is invisible until
/// a user loses work. The library's own services are registered separately by
/// <see cref="EnigmaAvaloniaServiceCollectionExtensions.AddEnigmaAvaloniaDesktop"/> — see that file for why the
/// two cannot share one.
/// </remarks>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers Core's services, the shell, the two pages and the platform services behind them.
        /// </summary>
        /// <remarks>
        /// Core's services are singletons because they are stateless. <b>Page ViewModels are singletons and
        /// their views transient:</b> each ViewModel holds work in progress — a file chosen for backup, a
        /// recovery half fed with codes — that must survive leaving the page and coming back, while a fresh
        /// control per navigation is what keeps the visual tree from leaking. Swapping either lifetime looks
        /// like a working app and silently breaks one of those two things.
        /// </remarks>
        public void AddEnigmaHardCopyDesktop()
        {
            // Core, and the pair the backup page uses as one.
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IBackupIdGenerator, RandomBackupIdGenerator>();
            services.AddSingleton<IBackupEncoder, BackupEncoder>();
            services.AddSingleton<IPdfComposer, PdfComposer>();
            services.AddSingleton<IBackupPdfBuilder, BackupPdfBuilder>();

            // Shell and platform services. The dialog service is built by hand because its constructor is
            // internal, and the container's activator only considers public ones. It adapts the library's
            // picker service into the IPickedFile / ISaveTarget shapes the ViewModels are tested against.
            services.AddSingleton<MainWindow>();
            services.AddSingleton(provider =>
                new StorageProviderFileDialogService(
                    provider.GetRequiredService<LibraryFileDialogs>(),
                    provider.GetRequiredService<ILogger<StorageProviderSaveTarget>>()));
            services.AddSingleton<IFileDialogService>(
                provider => provider.GetRequiredService<StorageProviderFileDialogService>());
            services.AddSingleton<IRecoveredFileSaver>(
                provider => provider.GetRequiredService<StorageProviderFileDialogService>());
            services.AddSingleton(_ => RecoveryTexts.Wording);

            // One recovery belongs to the ViewModel that gets it, so nobody else may be handed the same one.
            services.AddTransient<RecoveryProgress>();
            services.AddSingleton<RecoveredFileWriter>();

            // The three shell seams the pages report through, the one interface they see of them, and the About dialog. Each wraps one of the
            // library's host-backed services and is registered by implementation type rather than by factory,
            // which is what keeps the library's own service names — IOverlayService, IInfoBarService,
            // IContentDialogService — out of this file and its IFileDialogService unambiguous.
            services.AddSingleton<IProgressOverlay, ProgressOverlay>();
            services.AddSingleton<INotificationService, NotificationService>();
            services.AddSingleton<IConfirmationService, ConfirmationService>();
            services.AddSingleton<IPageInteraction, PageInteraction>();
            services.AddSingleton(_ => new DiscardQuestion
            {
                Title = Strings.ConfirmStartOverTitle,
                Body = Strings.ConfirmStartOverBody,
                ConfirmText = Strings.ConfirmStartOverConfirm,
                CancelText = Strings.ConfirmStartOverCancel,
            });
            services.AddSingleton<IAboutDialogService, AboutDialogService>();

            // The safety net (FEATURE-555A). The dialog is one instance under two names: App hands it the window's
            // dialog host by its concrete type, and the reporter sees only the seam it is tested against.
            services.AddSingleton<ErrorDialog>();
            services.AddSingleton<IErrorDialog>(provider => provider.GetRequiredService<ErrorDialog>());
            services.AddSingleton<IUnhandledErrorReporter, UnhandledErrorReporter>();

            // The preference file, the settings in use that are read from it, and the variant they select. The store is built by hand because its path is
            // a plain string the container has no way to supply — and passing it in is what lets a test point
            // the same class at a temporary file.
            services.AddSingleton<IAppSettingsStore>(provider => new AppSettingsStore(
                provider.GetRequiredService<ILogger<AppSettingsStore>>(),
                AppSettingsStore.DefaultFilePath));
            services.AddSingleton<CurrentSettings>();
            services.AddSingleton<IThemeService, ThemeService>();

            // Pages: the view fresh each time, the ViewModel kept.
            services.AddTransient<BackupView>();
            services.AddTransient<RecoverView>();
            services.AddTransient<SettingsView>();
            services.AddSingleton<BackupViewModel>();
            services.AddSingleton<RecoverViewModel>();
            services.AddSingleton<SettingsViewModel>();

            // The shell's rail icons are passed in rather than resolved by the container: turning a Phosphor
            // glyph into a Geometry needs Avalonia's platform render interface, so resolving them from a type
            // would tie this registration to a live rendering platform. This factory runs at first resolution,
            // by which time the app has one.
            services.AddSingleton(provider => new MainWindowViewModel(
                provider,
                provider.GetRequiredService<LibraryNavigation>(),
                provider.GetRequiredService<SettingsViewModel>(),
                AppIcons.Backup,
                AppIcons.Recover,
                AppIcons.Settings));
        }
    }
}
