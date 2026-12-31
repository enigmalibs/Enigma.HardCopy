using System;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Services;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Recover.Hosting;
using Enigma.HardCopy.Recover.Resources;
using Enigma.HardCopy.Recover.Services;
using Enigma.HardCopy.Recover.UnitTests.TestDoubles;
using Enigma.HardCopy.Recover.ViewModels;
using Enigma.HardCopy.Recover.Views;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Recovery;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.HardCopy.Recover.UnitTests.Hosting;

/// <summary>
/// The container wiring, asserted rather than discovered on a phone: a missing registration is a crash at the
/// first tap, and a wrong lifetime is worse — a singleton view would be handed to a recreated activity while
/// still attached to the old one.
/// </summary>
/// <remarks>
/// Registrations are checked as descriptors. The view is deliberately left unresolved: a control needs a
/// rendering platform, which the running app proves.
/// </remarks>
public sealed class ServiceCollectionExtensionsTests
{
    [Theory]
    [InlineData(typeof(IContentDialogService), typeof(ContentDialogService))]
    [InlineData(typeof(IInfoBarService), typeof(InfoBarService))]
    [InlineData(typeof(IFileDialogService), typeof(FileDialogService))]
    public void AddEnigmaAvaloniaDesktop_RegistersTheLibrarysService_AsASingleton(Type service, Type implementation)
    {
        ServiceCollection services = [];

        services.AddEnigmaAvaloniaDesktop();

        ServiceDescriptor descriptor = DescriptorFor(services, service);
        Assert.Equal(implementation, descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    // A phone app with one screen has no rail to navigate, no run to put behind an overlay and no folder to pick:
    // registering those services would only invite a call whose host was never placed.
    [Fact]
    public void AddEnigmaAvaloniaDesktop_RegistersOnlyWhatThisAppUses()
    {
        ServiceCollection services = [];

        services.AddEnigmaAvaloniaDesktop();

        Assert.Equal(3, services.Count);
        Assert.DoesNotContain(services, d => d.ServiceType == typeof(INavigationService));
        Assert.DoesNotContain(services, d => d.ServiceType == typeof(IOverlayService));
        Assert.DoesNotContain(services, d => d.ServiceType == typeof(IFolderDialogService));
    }

    [Fact]
    public void AddEnigmaAvaloniaDesktop_LeavesAnEarlierRegistrationAlone()
    {
        InfoBarService mine = new();
        ServiceCollection services = [];
        services.AddSingleton<IInfoBarService>(mine);

        services.AddEnigmaAvaloniaDesktop();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.Same(mine, provider.GetRequiredService<IInfoBarService>());
    }

    [Fact]
    public void AddEnigmaHardCopyRecover_RegistersTheMainView_AsTransient()
    {
        ServiceCollection services = [];

        services.AddEnigmaHardCopyRecover();

        Assert.Equal(ServiceLifetime.Transient, DescriptorFor(services, typeof(MainView)).Lifetime);
    }

    /// <summary>The confirmation service is shared; what it asks before discarding a session is this app's.</summary>
    [Fact]
    public void AddEnigmaHardCopyRecover_WordsTheDiscardQuestion_AsANewSession()
    {
        ServiceCollection services = [];
        services.AddEnigmaHardCopyRecover();
        using ServiceProvider provider = services.BuildServiceProvider();

        DiscardQuestion question = provider.GetRequiredService<DiscardQuestion>();

        Assert.Equal(Strings.ConfirmNewSessionTitle, question.Title);
        Assert.Equal(Strings.ConfirmNewSessionBody, question.Body);
        Assert.Equal(Strings.ConfirmNewSessionConfirm, question.ConfirmText);
        Assert.Equal(Strings.ConfirmNewSessionCancel, question.CancelText);
    }

    /// <summary>
    /// The safety net: the reporter is resolvable, and the banner App tells about a view is the very one the reporter
    /// shows on — two instances would leave the reporter waiting for a view that never comes.
    /// </summary>
    [Fact]
    public void AddEnigmaHardCopyRecover_ResolvesTheSafetyNet_OverOneBanner()
    {
        ServiceCollection services = [];
        services.AddLogging();
        services.AddEnigmaAvaloniaDesktop();
        services.AddEnigmaHardCopyRecover();
        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.IsType<UnhandledErrorReporter>(provider.GetRequiredService<IUnhandledErrorReporter>());
        Assert.Same(provider.GetRequiredService<ErrorBanner>(), provider.GetRequiredService<IErrorDialog>());
    }

    // The session must survive the Android lifetime building a new view for a recreated activity.
    [Theory]
    [InlineData(typeof(ScanSessionViewModel))]
    [InlineData(typeof(ICameraScanner))]
    [InlineData(typeof(IHapticFeedback))]
    [InlineData(typeof(IRecoveredFileSaver))]
    [InlineData(typeof(INotificationService))]
    [InlineData(typeof(IConfirmationService))]
    [InlineData(typeof(IUserInteraction))]
    public void AddEnigmaHardCopyRecover_RegistersTheSessionAndItsServices_AsSingletons(Type service)
    {
        ServiceCollection services = [];

        services.AddEnigmaHardCopyRecover();

        Assert.Equal(ServiceLifetime.Singleton, DescriptorFor(services, service).Lifetime);
    }

    [Theory]
    [InlineData(typeof(ICameraScanner), typeof(UnavailableCameraScanner))]
    [InlineData(typeof(IHapticFeedback), typeof(NoHapticFeedback))]
    public void AddEnigmaHardCopyRecover_WithoutAPlatformHead_FallsBackToAnHonestDefault(Type service, Type fallback)
    {
        ServiceCollection services = [];

        services.AddEnigmaHardCopyRecover();

        Assert.Equal(fallback, DescriptorFor(services, service).ImplementationType);
    }

    // App registers the platform head's services first; the defaults must not displace them.
    [Fact]
    public void AddEnigmaHardCopyRecover_LeavesThePlatformHeadsScannerAndHapticsAlone()
    {
        ServiceCollection services = [];
        services.AddSingleton<ICameraScanner, FakeCameraScanner>();
        services.AddSingleton<IHapticFeedback, RecordingHapticFeedback>();

        services.AddEnigmaHardCopyRecover();

        Assert.Equal(typeof(FakeCameraScanner), DescriptorFor(services, typeof(ICameraScanner)).ImplementationType);
        Assert.Equal(typeof(RecordingHapticFeedback), DescriptorFor(services, typeof(IHapticFeedback)).ImplementationType);
    }

    // Everything behind the ViewModel is constructible without a rendering platform, so the whole graph is resolved
    // here rather than discovered on a phone.
    [Fact]
    public void TheSessionViewModel_ResolvesFromTheFullRegistration()
    {
        ServiceCollection services = [];
        services.AddLogging();
        services.AddEnigmaAvaloniaDesktop();
        services.AddEnigmaHardCopyRecover();

        using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = false,
            ValidateScopes = true,
        });

        ScanSessionViewModel session = provider.GetRequiredService<ScanSessionViewModel>();
        Assert.Same(session, provider.GetRequiredService<ScanSessionViewModel>());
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
        services.AddEnigmaHardCopyRecover();
        using ServiceProvider provider = services.BuildServiceProvider();
        RecoveryProgress progress = provider.GetRequiredService<ScanSessionViewModel>().Progress;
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

    private static ServiceDescriptor DescriptorFor(ServiceCollection services, Type service)
        => Assert.Single(services, descriptor => descriptor.ServiceType == service);
}
