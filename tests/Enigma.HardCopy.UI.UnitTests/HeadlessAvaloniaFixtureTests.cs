using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Threading;
using Enigma.HardCopy.TestSupport;
using Xunit;
using Xunit.Sdk;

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

    // Without it, a fixture that passes the test's token would pass one that is never cancelled.
    [Fact]
    public async Task TheTestsOwnContext_GoesAlong()
    {
        ITest? test = TestContext.Current.Test;
        Assert.NotNull(test);

        await ui.RunAsync(async () =>
        {
            Assert.Same(test, TestContext.Current.Test);
            await Task.Yield();
            Assert.Same(test, TestContext.Current.Test);
        });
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

    [Fact]
    public async Task ABindingThatDoesNotWork_FailsTheTest()
    {
        InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => ui.RunAsync(async () =>
            {
                TextBlock text = new() { [!TextBlock.TextProperty] = new Binding("NoSuchProperty") { Source = "a string" } };
                Window window = await text.ShowAsync();
                window.Close();
            }));

        Assert.Contains("NoSuchProperty", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ShownText_IsSeen_AndDrawn()
        => await ui.RunAsync(async () =>
        {
            StackPanel panel = new()
            {
                Children = { new TextBlock { Text = "here" }, new TextBlock { Text = "hidden", IsVisible = false } },
            };

            Window window = await panel.ShowAsync();

            Assert.Equal(["here"], window.VisibleTexts());
            Assert.True(window.CountColours() > 1);
            window.Close();
        });
}
