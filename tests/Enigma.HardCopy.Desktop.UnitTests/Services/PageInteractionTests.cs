using System.IO;
using System.Threading.Tasks;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.Desktop.UnitTests.TestDoubles;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests.Services;

/// <summary>
/// The one interface the pages see of the overlay, the info bar and the questions.
/// </summary>
public sealed class PageInteractionTests
{
    private readonly FakeProgressOverlay _overlay = new();
    private readonly FakeNotificationService _notifications = new();
    private readonly FakeConfirmationService _confirmations = new();

    [Fact]
    public async Task TheWork_RunsBehindTheCard()
    {
        PageInteraction interaction = Create();

        await interaction.RunBehindCardAsync(
            "title",
            () =>
            {
                Assert.True(_overlay.IsShowing);
                interaction.ReportStage("stage");

                return Task.CompletedTask;
            });

        Assert.False(_overlay.IsShowing);
        Assert.Equal(["title"], _overlay.Titles);
        Assert.Equal(["stage"], _overlay.Stages);
        Assert.False(_overlay.LastCardOfferedCancel);
    }

    // A card that stays up leaves the whole window unusable.
    [Fact]
    public async Task FailingWork_TakesTheCardDown_AndFailsTheRun()
    {
        IOException failure = new("disk full");

        Assert.Same(
            failure,
            await Assert.ThrowsAsync<IOException>(
                () => Create().RunBehindCardAsync("title", () => Task.FromException(failure))));
        Assert.False(_overlay.IsShowing);
    }

    [Fact]
    public async Task MessagesAndQuestions_ReachTheirServices()
    {
        PageInteraction interaction = Create();
        _confirmations.AgreeToDiscard = false;

        interaction.Publish(StatusMessage.Success("done"));

        Assert.Equal(StatusMessage.Success("done"), _notifications.Last);
        Assert.False(await interaction.ConfirmDiscardAsync());
        Assert.Equal(1, _confirmations.DiscardAsks);
    }

    private PageInteraction Create() => new(_overlay, _notifications, _confirmations);
}
