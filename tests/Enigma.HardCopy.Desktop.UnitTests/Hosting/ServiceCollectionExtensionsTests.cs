using System;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Services;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Desktop.Hosting;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.Settings;
using Enigma.HardCopy.Desktop.ViewModels;
using Enigma.HardCopy.Desktop.Views;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Recovery;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;
using AppAbout = Enigma.HardCopy.Desktop.Services.IAboutDialogService;
using AppConfirmations = Enigma.HardCopy.UI.Services.IConfirmationService;
using AppErrorDialog = Enigma.HardCopy.Desktop.Services.ErrorDialog;
using AppErrorReporter = Enigma.HardCopy.UI.Services.IUnhandledErrorReporter;
using AppErrorSeam = Enigma.HardCopy.UI.Services.IErrorDialog;
using AppFileDialogs = Enigma.HardCopy.Desktop.Services.IFileDialogService;
using AppNotifications = Enigma.HardCopy.UI.Services.INotificationService;
using AppPageInteraction = Enigma.HardCopy.Desktop.Services.IPageInteraction;
using AppPdfBuilder = Enigma.HardCopy.Desktop.Services.IBackupPdfBuilder;
using AppProgressOverlay = Enigma.HardCopy.Desktop.Services.IProgressOverlay;
using AppTheming = Enigma.HardCopy.Desktop.Services.IThemeService;
using DiscardQuestion = Enigma.HardCopy.UI.Services.DiscardQuestion;
using IRecoveredFileSaver = Enigma.HardCopy.UI.Services.IRecoveredFileSaver;

namespace Enigma.HardCopy.Desktop.UnitTests.Hosting;

/// <summary>
/// The container wiring, asserted rather than discovered at run time: a missing registration is a blank window
/// with a line in the log, and a wrong <b>lifetime</b> is worse — a transient page ViewModel silently discards
/// the user's chosen file on every page switch, and a singleton view leaks its visual tree instead.
/// </summary>
/// <remarks>
/// <para>
/// The application's own <c>IFileDialogService</c> is reached through an alias: the control library declares an
/// interface of the same name, and a file that imports both namespaces without one does not compile
/// (<c>CS0104</c>). Bare names here are therefore the library's.
/// </para>
/// <para>
/// Registrations are checked as descriptors, and only the services that need no windowing platform are
/// actually resolved. <see cref="MainWindow"/>, the two views and <see cref="MainWindowViewModel"/> are
/// deliberately left unresolved: a <c>Window</c> needs a windowing platform, and the shell ViewModel's factory
/// resolves Phosphor icon geometry, which needs a render interface. Both are verified in the running app.
/// </para>
/// </remarks>
public sealed class ServiceCollectionExtensionsTests
{
    [Theory]
    [InlineData(typeof(INavigationService), typeof(NavigationService))]
    [InlineData(typeof(IContentDialogService), typeof(ContentDialogService))]
    [InlineData(typeof(IOverlayService), typeof(OverlayService))]
    [InlineData(typeof(IInfoBarService), typeof(InfoBarService))]
    [InlineData(typeof(IFileDialogService), typeof(FileDialogService))]
    [InlineData(typeof(IFolderDialogService), typeof(FolderDialogService))]
    public void AddEnigmaAvaloniaDesktop_RegistersTheLibrarysService_AsASingleton(Type service, Type implementation)
    {
        ServiceCollection services = [];

        services.AddEnigmaAvaloniaDesktop();

        ServiceDescriptor descriptor = DescriptorFor(services, service);
        Assert.Equal(implementation, descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void AddEnigmaAvaloniaDesktop_RegistersNothingElse()
    {
        ServiceCollection services = [];

        services.AddEnigmaAvaloniaDesktop();

        Assert.Equal(6, services.Count);
    }

    [Fact]
    public void AddEnigmaAvaloniaDesktop_LeavesAnEarlierRegistrationAlone()
    {
        NavigationService mine = new();
        ServiceCollection services = [];
        services.AddSingleton<INavigationService>(mine);

        services.AddEnigmaAvaloniaDesktop();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Same(mine, provider.GetRequiredService<INavigationService>());
    }

    [Fact]
    public void AddEnigmaAvaloniaDesktop_RegistersServicesThatCanBeBuilt()
    {
        ServiceCollection services = [];
        services.AddEnigmaAvaloniaDesktop();

        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<INavigationService>());
        Assert.NotNull(provider.GetRequiredService<IContentDialogService>());
        Assert.NotNull(provider.GetRequiredService<IOverlayService>());
        Assert.NotNull(provider.GetRequiredService<IInfoBarService>());
        Assert.NotNull(provider.GetRequiredService<IFileDialogService>());
        Assert.NotNull(provider.GetRequiredService<IFolderDialogService>());
    }

    [Theory]
    [InlineData(typeof(TimeProvider), ServiceLifetime.Singleton)]
    [InlineData(typeof(IBackupIdGenerator), ServiceLifetime.Singleton)]
    [InlineData(typeof(IBackupEncoder), ServiceLifetime.Singleton)]
    [InlineData(typeof(IPdfComposer), ServiceLifetime.Singleton)]
    [InlineData(typeof(AppPdfBuilder), ServiceLifetime.Singleton)]
    [InlineData(typeof(AppPageInteraction), ServiceLifetime.Singleton)]
    [InlineData(typeof(AppFileDialogs), ServiceLifetime.Singleton)]
    [InlineData(typeof(AppProgressOverlay), ServiceLifetime.Singleton)]
    [InlineData(typeof(AppNotifications), ServiceLifetime.Singleton)]
    [InlineData(typeof(AppConfirmations), ServiceLifetime.Singleton)]
    [InlineData(typeof(AppAbout), ServiceLifetime.Singleton)]
    [InlineData(typeof(AppErrorDialog), ServiceLifetime.Singleton)]
    [InlineData(typeof(AppErrorSeam), ServiceLifetime.Singleton)]
    [InlineData(typeof(AppErrorReporter), ServiceLifetime.Singleton)]
    [InlineData(typeof(IAppSettingsStore), ServiceLifetime.Singleton)]
    [InlineData(typeof(CurrentSettings), ServiceLifetime.Singleton)]
    [InlineData(typeof(AppTheming), ServiceLifetime.Singleton)]
    [InlineData(typeof(MainWindow), ServiceLifetime.Singleton)]
    [InlineData(typeof(MainWindowViewModel), ServiceLifetime.Singleton)]
    public void AddEnigmaHardCopyDesktop_RegistersTheShellsService_WithTheRightLifetime(Type service, ServiceLifetime lifetime)
    {
        ServiceCollection services = [];

        services.AddEnigmaHardCopyDesktop();

        Assert.Equal(lifetime, DescriptorFor(services, service).Lifetime);
    }

    /// <summary>
    /// The lifetime split that carries the page-state guarantee: the ViewModel outlives the navigation, the
    /// control does not.
    /// </summary>
    /// <param name="view">The page's view.</param>
    /// <param name="viewModel">The page's ViewModel.</param>
    [Theory]
    [InlineData(typeof(BackupView), typeof(BackupViewModel))]
    [InlineData(typeof(RecoverView), typeof(RecoverViewModel))]
    [InlineData(typeof(SettingsView), typeof(SettingsViewModel))]
    public void AddEnigmaHardCopyDesktop_RegistersPageViewsTransient_AndPageViewModelsSingleton(Type view, Type viewModel)
    {
        ServiceCollection services = [];

        services.AddEnigmaHardCopyDesktop();

        Assert.Equal(ServiceLifetime.Transient, DescriptorFor(services, view).Lifetime);
        Assert.Equal(ServiceLifetime.Singleton, DescriptorFor(services, viewModel).Lifetime);
    }

    [Fact]
    public void AddEnigmaHardCopyDesktop_RegistersTheApplicationsOwnPickerService_OverTheLibrarys()
    {
        ServiceCollection services = [];
        services.AddLogging();
        services.AddEnigmaAvaloniaDesktop();
        services.AddEnigmaHardCopyDesktop();

        using ServiceProvider provider = services.BuildServiceProvider();

        AppFileDialogs dialogs = provider.GetRequiredService<AppFileDialogs>();
        Assert.NotSame(provider.GetRequiredService<IFileDialogService>(), dialogs);
        Assert.Same(dialogs, provider.GetRequiredService<IRecoveredFileSaver>());
    }

    [Fact]
    public void ThePagesAndTheirDependencies_AreResolvable()
    {
        ServiceCollection services = [];
        services.AddLogging();
        services.AddEnigmaAvaloniaDesktop();
        services.AddEnigmaHardCopyDesktop();

        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<TimeProvider>());
        Assert.NotNull(provider.GetRequiredService<IBackupIdGenerator>());
        Assert.NotNull(provider.GetRequiredService<IBackupEncoder>());
        Assert.NotNull(provider.GetRequiredService<IPdfComposer>());
        Assert.NotNull(provider.GetRequiredService<AppFileDialogs>());
        Assert.NotNull(provider.GetRequiredService<BackupViewModel>());
        Assert.NotNull(provider.GetRequiredService<RecoverViewModel>());
        Assert.NotNull(provider.GetRequiredService<SettingsViewModel>());
    }

    /// <summary>
    /// The page's recovery is its own object, and what it logs is found under its own name, not the page's.
    /// </summary>
    [Fact]
    public async Task ThePagesRecovery_IsItsOwn_AndLogsUnderItsOwnName()
    {
        using RecordingLoggers loggers = new();
        ServiceCollection services = [];
        services.AddLogging(logging => logging.AddProvider(loggers));
        services.AddEnigmaAvaloniaDesktop();
        services.AddEnigmaHardCopyDesktop();
        using ServiceProvider provider = services.BuildServiceProvider();
        RecoveryProgress progress = provider.GetRequiredService<RecoverViewModel>().Progress;
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(600));

        foreach (string code in backup.Codes)
        {
            progress.AddCode(code);
        }

        progress.Refresh();
        await progress.AssembleAsync(TestContext.Current.CancellationToken);

        Assert.NotSame(progress, provider.GetRequiredService<RecoveryProgress>());
        Assert.Equal(typeof(RecoveryProgress).ToString(), Assert.Single(loggers.Entries).Category);
    }

    /// <summary>
    /// The preference seams. The store is registered by factory rather than by type — its path is a plain
    /// string the container cannot supply — so resolving it is the only way to know the factory is right.
    /// </summary>
    [Fact]
    public void ThePreferenceSeams_AreResolvable()
    {
        ServiceCollection services = [];
        services.AddLogging();
        services.AddEnigmaAvaloniaDesktop();
        services.AddEnigmaHardCopyDesktop();

        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<IAppSettingsStore>());
        Assert.NotNull(provider.GetRequiredService<AppTheming>());
    }

    /// <summary>
    /// The three shell seams are required constructor dependencies of both pages, so a missing one is a
    /// startup failure rather than a page that quietly stops reporting anything.
    /// </summary>
    [Fact]
    public void TheShellSeams_AreResolvable_OverTheLibrarysHostBackedServices()
    {
        ServiceCollection services = [];
        services.AddLogging();
        services.AddEnigmaAvaloniaDesktop();
        services.AddEnigmaHardCopyDesktop();

        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<AppProgressOverlay>());
        Assert.NotNull(provider.GetRequiredService<AppNotifications>());
        Assert.NotNull(provider.GetRequiredService<AppConfirmations>());
        Assert.NotNull(provider.GetRequiredService<AppAbout>());
    }

    /// <summary>The confirmation service is shared; what it asks before discarding a recovery is this app's.</summary>
    [Fact]
    public void AddEnigmaHardCopyDesktop_WordsTheDiscardQuestion_AsStartingOver()
    {
        ServiceCollection services = [];
        services.AddEnigmaHardCopyDesktop();
        using ServiceProvider provider = services.BuildServiceProvider();

        DiscardQuestion question = provider.GetRequiredService<DiscardQuestion>();

        Assert.Equal(Strings.ConfirmStartOverTitle, question.Title);
        Assert.Equal(Strings.ConfirmStartOverBody, question.Body);
        Assert.Equal(Strings.ConfirmStartOverConfirm, question.ConfirmText);
        Assert.Equal(Strings.ConfirmStartOverCancel, question.CancelText);
    }

    /// <summary>
    /// The safety net: the reporter is resolvable, and the dialog App hands the window's host to is the very one
    /// the reporter shows on — two instances would leave the reporter waiting for a host that never comes.
    /// </summary>
    [Fact]
    public void TheSafetyNet_IsResolvable_OverOneErrorDialog()
    {
        ServiceCollection services = [];
        services.AddLogging();
        services.AddEnigmaAvaloniaDesktop();
        services.AddEnigmaHardCopyDesktop();

        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<AppErrorReporter>());
        Assert.Same(provider.GetRequiredService<AppErrorDialog>(), provider.GetRequiredService<AppErrorSeam>());
    }

    [Fact]
    public void ThePageViewModels_AreTheSameInstanceEveryTime()
    {
        ServiceCollection services = [];
        services.AddLogging();
        services.AddEnigmaAvaloniaDesktop();
        services.AddEnigmaHardCopyDesktop();

        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.Same(provider.GetRequiredService<BackupViewModel>(), provider.GetRequiredService<BackupViewModel>());
        Assert.Same(provider.GetRequiredService<RecoverViewModel>(), provider.GetRequiredService<RecoverViewModel>());
        Assert.Same(provider.GetRequiredService<SettingsViewModel>(), provider.GetRequiredService<SettingsViewModel>());
    }

    private static ServiceDescriptor DescriptorFor(IServiceCollection services, Type service)
        => Assert.Single(services, descriptor => descriptor.ServiceType == service);
}
