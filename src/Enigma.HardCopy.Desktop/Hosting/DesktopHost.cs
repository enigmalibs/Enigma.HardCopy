using System;
using Enigma.HardCopy.Desktop.Diagnostics;
using Enigma.HardCopy.Desktop.Settings;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Enigma.HardCopy.Desktop.Hosting;

/// <summary>
/// How the application's host begins and ends. Apart from <see cref="App"/> so that both can be tested without a
/// windowing platform.
/// </summary>
internal static class DesktopHost
{
    /// <summary>Configures the host: where it reads its configuration, where it logs, and every service.</summary>
    /// <returns>The builder, ready to be built.</returns>
    /// <remarks>
    /// The content root is the application's own directory. The default is the directory the application was started
    /// in, and from there it would read, and watch, any <c>appsettings.json</c> that happens to lie around.
    /// </remarks>
    internal static HostApplicationBuilder CreateBuilder()
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory,
        });

        // Console + Debug sinks only — this app writes no log files (validated decision).
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole();
        builder.Logging.AddDebug();

        builder.Services.AddEnigmaAvaloniaDesktop();
        builder.Services.AddEnigmaHardCopyDesktop();

        return builder;
    }

    /// <summary>Records that the application is up: what anybody who reads its log needs to know first.</summary>
    /// <param name="logger">Where it is recorded.</param>
    /// <param name="theme">The appearance the user last chose.</param>
    /// <exception cref="ArgumentNullException"><paramref name="logger"/> is <see langword="null"/>.</exception>
    internal static void LogStarted(ILogger logger, AppTheme theme)
    {
        ArgumentNullException.ThrowIfNull(logger);

        logger.LogInformation(
            "{Product} {Version} started, theme {Theme}.",
            ProductInformation.DisplayName,
            ProductInformation.Version,
            theme);
    }

    /// <summary>Stops and disposes the host, once the last window is closed.</summary>
    /// <param name="host">The application's host.</param>
    /// <param name="errors">The safety net the host's container owns.</param>
    /// <remarks>
    /// The safety net is detached first, so that a late report does not go through a disposed logger. Disposing is what
    /// writes out the console logger's queue: without it the last lines, the interesting ones, can be lost.
    /// </remarks>
    internal static void Shutdown(IHost host, IUnhandledErrorReporter errors)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(errors);

        errors.ShutdownStarted();
        UnhandledExceptionHooks.Detach();

        try
        {
            // Blocking is right here: the message loop has ended, so there is nothing to return to.
            host.StopAsync().GetAwaiter().GetResult();
        }
        finally
        {
            host.Dispose();
        }
    }
}
