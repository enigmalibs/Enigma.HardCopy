using System;
using System.Collections.Generic;
using System.IO;
using Enigma.HardCopy.Desktop.Diagnostics;
using Enigma.HardCopy.Desktop.Hosting;
using Enigma.HardCopy.Desktop.Settings;
using Enigma.HardCopy.Desktop.ViewModels;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests.Hosting;

/// <summary>
/// How the application's host begins and ends.
/// </summary>
/// <remarks>
/// The working directory and the exception hooks belong to the process, so these tests run while no other does.
/// </remarks>
[Collection(ProcessStateCollection.Name)]
public sealed class DesktopHostTests : IDisposable
{
    private readonly string _workingDirectory = Environment.CurrentDirectory;

    public void Dispose()
    {
        Environment.CurrentDirectory = _workingDirectory;
        UnhandledExceptionHooks.ResetForTests();
    }

    [Fact]
    public void TheStart_IsLogged_WithTheVersionAndTheTheme()
    {
        RecordingLogger<App> logger = new();

        DesktopHost.LogStarted(logger, AppTheme.Dark);

        (LogLevel level, string message) = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, level);
        Assert.Equal($"{ProductInformation.DisplayName} {ProductInformation.Version} started, theme Dark.", message);
    }

    [Fact]
    public void TheContentRoot_IsTheApplicationsDirectory_WhereverItWasStarted()
    {
        Environment.CurrentDirectory = Path.GetTempPath();

        HostApplicationBuilder builder = DesktopHost.CreateBuilder();

        Assert.Equal(AppContext.BaseDirectory, builder.Environment.ContentRootPath);
    }

    [Fact]
    public void TheBuiltHost_ProvidesThePages()
    {
        using IHost host = DesktopHost.CreateBuilder().Build();

        Assert.NotNull(host.Services.GetRequiredService<BackupViewModel>());
        Assert.NotNull(host.Services.GetRequiredService<RecoverViewModel>());
    }

    [Fact]
    public void Shutdown_DisposesTheHost_AfterTheSafetyNetIsDetached()
    {
        RecordingReporter reporter = new();
        HostApplicationBuilder builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Services.AddSingleton<LateService>();
        IHost host = builder.Build();
        LateService service = host.Services.GetRequiredService<LateService>();
        UnhandledExceptionHooks.Attach(reporter);

        DesktopHost.Shutdown(host, reporter);

        Assert.True(service.IsDisposed);
        Assert.True(reporter.IsShuttingDown);
        Assert.Empty(reporter.Reported);
    }

    /// <summary>A service that still has something to report while it is disposed.</summary>
    private sealed class LateService : IDisposable
    {
        internal bool IsDisposed { get; private set; }

        public void Dispose()
        {
            IsDisposed = true;
            UnhandledExceptionHooks.Report(new InvalidOperationException("too late"), UnhandledErrorSource.FireAndForget);
        }
    }

    private sealed class RecordingReporter : IUnhandledErrorReporter
    {
        internal List<Exception> Reported { get; } = [];

        internal bool IsShuttingDown { get; private set; }

        public void Report(Exception exception, UnhandledErrorSource source) => Reported.Add(exception);

        public void ShutdownStarted() => IsShuttingDown = true;
    }
}
