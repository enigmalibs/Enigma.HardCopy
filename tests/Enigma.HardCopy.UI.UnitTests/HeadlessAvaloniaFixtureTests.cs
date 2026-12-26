using System;
using System.Threading.Tasks;
using Avalonia.Threading;
using Enigma.HardCopy.TestSupport;
using Xunit;

namespace Enigma.HardCopy.UI.UnitTests;

/// <summary>
/// The promises every test on the UI thread leans on.
/// </summary>
public sealed class HeadlessAvaloniaFixtureTests(HeadlessAvaloniaFixture<TestApp> ui)
{
    [Fact]
    public async Task WorkAndItsContinuations_RunOnTheUiThread()
    {
        await ui.RunAsync(async () =>
        {
            Assert.True(Dispatcher.UIThread.CheckAccess());
            await Task.Run(static () => { });
            Assert.True(Dispatcher.UIThread.CheckAccess());
        });

        Assert.False(Dispatcher.UIThread.CheckAccess());
    }

    [Fact]
    public async Task AFailure_ReachesTheTest_AndTheNextWorkStillRuns()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => ui.RunAsync(() => throw new InvalidOperationException("the test's own")));

        bool ran = false;
        await ui.RunAsync(() => ran = true);
        Assert.True(ran);
    }
}
