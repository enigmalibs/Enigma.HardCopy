using System;
using Enigma.HardCopy.Recover.Resources;
using Enigma.HardCopy.Recover.Services;
using Enigma.HardCopy.Recover.UnitTests.TestDoubles;
using Enigma.HardCopy.UI;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.HardCopy.Recover.UnitTests.Services;

/// <summary>
/// The safety net as the phone shows it: the shared reporter over the banner, with the UI thread replaced by the
/// calling one.
/// </summary>
public sealed class ErrorBannerTests
{
    private readonly FakeNotificationService _notifications = new();

    [Fact]
    public void AnUnhandledError_IsOneBanner_ThatSaysTheCodesAreKept()
    {
        (UnhandledErrorReporter reporter, ErrorBanner banner) = Create();
        banner.ViewReady();

        reporter.Report(new InvalidOperationException("the decoder failed"), UnhandledErrorSource.Dispatcher);

        Assert.Equal(StatusMessage.Error(Strings.UnhandledError), Assert.Single(_notifications.Published));
    }

    [Fact]
    public void AnErrorBeforeAnyViewIsOnScreen_WaitsForOne()
    {
        (UnhandledErrorReporter reporter, ErrorBanner banner) = Create();

        reporter.Report(new InvalidOperationException("too early"), UnhandledErrorSource.Startup);
        Assert.Empty(_notifications.Published);

        banner.ViewReady();
        Assert.Single(_notifications.Published);

        // A recreated activity brings a new view, not the old error.
        banner.ViewReady();
        Assert.Single(_notifications.Published);
    }

    // A handler that fails on every camera frame must not put up a banner thirty times a second.
    [Fact]
    public void TheSameErrorAgain_IsNotShownAgain()
    {
        (UnhandledErrorReporter reporter, ErrorBanner banner) = Create();
        banner.ViewReady();

        for (int frame = 0; frame < 30; frame++)
        {
            reporter.Report(new InvalidOperationException("this frame failed"), UnhandledErrorSource.Dispatcher);
        }

        Assert.Single(_notifications.Published);
    }

    [Fact]
    public void AnErrorThatEndsTheProcess_IsNotShown()
    {
        (UnhandledErrorReporter reporter, ErrorBanner banner) = Create();
        banner.ViewReady();

        reporter.Report(new InvalidOperationException("the end"), UnhandledErrorSource.AppDomain);

        Assert.Empty(_notifications.Published);
    }

    private (UnhandledErrorReporter Reporter, ErrorBanner Banner) Create()
    {
        ErrorBanner banner = new(_notifications);
        UnhandledErrorReporter reporter = new(
            banner,
            TimeProvider.System,
            NullLogger<UnhandledErrorReporter>.Instance,
            static action => action());

        return (reporter, banner);
    }
}
